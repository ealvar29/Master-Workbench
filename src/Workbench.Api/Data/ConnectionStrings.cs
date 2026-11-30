namespace Workbench.Api.Data;

public static class ConnectionStrings
{
    // Railway exposes Postgres as a URL (postgresql://user:pass@host:port/db),
    // but Npgsql expects key=value pairs. Accept either form.
    public static string ToNpgsql(string value)
    {
        if (!value.StartsWith("postgres://") && !value.StartsWith("postgresql://"))
            return value;

        var uri = new Uri(value);
        var userInfo = uri.UserInfo.Split(':', 2);

        return $"Host={uri.Host};Port={(uri.Port > 0 ? uri.Port : 5432)};" +
               $"Database={uri.AbsolutePath.TrimStart('/')};" +
               $"Username={Uri.UnescapeDataString(userInfo[0])};" +
               $"Password={Uri.UnescapeDataString(userInfo.ElementAtOrDefault(1) ?? "")};" +
               "SSL Mode=Prefer";
    }
}
