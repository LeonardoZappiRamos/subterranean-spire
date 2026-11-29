using Npgsql;
using SubterraneanSpire.Api;
using Xunit;

public class ConnectionStringTests
{
    [Fact]
    public void Converts_postgres_url()
    {
        var cs = new NpgsqlConnectionStringBuilder(
            ConnectionString.Normalize("postgresql://spire:p%40ss%3Aword@dpg-abc-a:6543/spire_db"));

        Assert.Equal("dpg-abc-a", cs.Host);
        Assert.Equal(6543, cs.Port);
        Assert.Equal("spire_db", cs.Database);
        Assert.Equal("spire", cs.Username);
        Assert.Equal("p@ss:word", cs.Password);
    }

    [Fact]
    public void Defaults_port_when_missing() =>
        Assert.Equal(5432, new NpgsqlConnectionStringBuilder(ConnectionString.Normalize("postgres://u:p@host/db")).Port);

    [Fact]
    public void Passes_key_value_through()
    {
        const string kv = "Host=localhost;Database=spire;Username=spire;Password=spire";
        Assert.Equal(kv, ConnectionString.Normalize(kv));
    }
}
