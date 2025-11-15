namespace RateLimiter.Model;

public class AppSettingsModel
{
    public ConnectionSettings DefaultConnection { get; set; }
}

public class ConnectionSettings
{
    public string Name { get; set; }
}
