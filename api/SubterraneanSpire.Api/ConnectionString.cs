using Npgsql;

namespace SubterraneanSpire.Api;

public static class ConnectionString
{
    // Hosts like Render hand out postgres://user:pass@host:port/db; Npgsql only takes key=value.
    // Anything that isn't a URL is passed through unchanged.
    public static string Normalize(string value)
    {
        if (!value.StartsWith("postgres://") && !value.StartsWith("postgresql://")) return value;

        var uri = new Uri(value);
        var user = uri.UserInfo.Split(':', 2);
        return new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = uri.AbsolutePath.TrimStart('/'),
            Username = Uri.UnescapeDataString(user[0]),
            Password = user.Length > 1 ? Uri.UnescapeDataString(user[1]) : null,
        }.ConnectionString;
    }
}
