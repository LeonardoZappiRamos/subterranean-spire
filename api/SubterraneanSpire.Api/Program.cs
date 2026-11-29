using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Npgsql;
using SubterraneanSpire.Api;
using SubterraneanSpire.Shared;

var builder = WebApplication.CreateBuilder(args);

var connectionString = ConnectionString.Normalize(builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default is not set"));
var caps = builder.Configuration.GetSection("ScoreCaps").Get<ScoreCaps>()
    ?? throw new InvalidOperationException("ScoreCaps is not set");
var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];

builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));

// Shared DTOs use public fields (Unity JsonUtility), System.Text.Json ignores fields by default.
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.IncludeFields = true);

// WebGL build runs on another origin (itch.io / portfolio).
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(origins).AllowAnyHeader().WithMethods("GET", "POST")));

builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // ponytail: trusts X-Forwarded-For from any proxy (Render/Railway/Fly sit in front).
    // Self-hosting without a proxy? Set KnownProxies or clients can spoof their IP past the rate limit.
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
});

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("submit", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

app.UseForwardedHeaders();
app.UseCors();
app.UseRateLimiter();

var db = app.Services.GetRequiredService<NpgsqlDataSource>();
await using (var cmd = db.CreateCommand("""
    CREATE TABLE IF NOT EXISTS scores (
        run_id           uuid        PRIMARY KEY,
        player_name      varchar(16) NOT NULL,
        score            int         NOT NULL,
        floor            int         NOT NULL,
        max_combo        real        NOT NULL,
        run_time_seconds real        NOT NULL,
        created_at       timestamptz NOT NULL DEFAULT now()
    );
    CREATE INDEX IF NOT EXISTS ix_scores_score ON scores (score DESC);
    """))
{
    await cmd.ExecuteNonQueryAsync();
}

app.MapGet("/health", async (NpgsqlDataSource db) =>
{
    await using var cmd = db.CreateCommand("SELECT 1");
    await cmd.ExecuteScalarAsync();
    return Results.Ok();
});

app.MapGet("/scores", async (NpgsqlDataSource db, int top = 10) =>
{
    await using var cmd = db.CreateCommand("""
        SELECT run_id, player_name, score, floor, max_combo, run_time_seconds
        FROM scores ORDER BY score DESC, created_at LIMIT $1
        """);
    cmd.Parameters.AddWithValue(Math.Clamp(top, 1, 100));

    var list = new ScoreList();
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
        list.items.Add(new ScoreEntry
        {
            runId = reader.GetGuid(0).ToString(),
            playerName = reader.GetString(1),
            score = reader.GetInt32(2),
            floor = reader.GetInt32(3),
            maxCombo = reader.GetFloat(4),
            runTimeSeconds = reader.GetFloat(5),
        });
    return list;
});

app.MapPost("/scores", async (ScoreEntry entry, NpgsqlDataSource db) =>
{
    if (ScoreRules.Validate(entry, caps) is { } error) return Results.BadRequest(error);

    // Same runId twice (offline queue re-send) is a no-op, the first submission wins.
    await using var cmd = db.CreateCommand("""
        WITH ins AS (
            INSERT INTO scores (run_id, player_name, score, floor, max_combo, run_time_seconds)
            VALUES ($1, $2, $3, $4, $5, $6)
            ON CONFLICT (run_id) DO NOTHING
            RETURNING score
        )
        SELECT count(*) + 1 FROM scores
        WHERE score > COALESCE((SELECT score FROM ins), (SELECT score FROM scores WHERE run_id = $1))
        """);
    cmd.Parameters.AddWithValue(Guid.Parse(entry.runId));
    cmd.Parameters.AddWithValue(entry.playerName.Trim());
    cmd.Parameters.AddWithValue(entry.score);
    cmd.Parameters.AddWithValue(entry.floor);
    cmd.Parameters.AddWithValue(entry.maxCombo);
    cmd.Parameters.AddWithValue(entry.runTimeSeconds);

    var rank = Convert.ToInt32(await cmd.ExecuteScalarAsync());
    return Results.Ok(new SubmitResult { rank = rank });
}).RequireRateLimiting("submit");

app.Run();
