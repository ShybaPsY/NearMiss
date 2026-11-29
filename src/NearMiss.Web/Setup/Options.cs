namespace NearMiss.Web.Setup;

public sealed class DatabaseOptions
{
    /// <summary>Apply pending EF Core migrations when the app starts (on for development and the container).</summary>
    public bool MigrateOnStartup { get; set; }
}

public sealed class DemoOptions
{
    /// <summary>Creates demo people and incidents on an empty database and offers one-click sign-in.</summary>
    public bool Enabled { get; set; }

    public string Password { get; set; } = "NearMiss-demo-2026";
}

public sealed class InitialAdminOptions
{
    public string? Email { get; set; }

    public string? Password { get; set; }

    public string Name { get; set; } = "Administrator";
}

public sealed class SiteOptions
{
    /// <summary>IANA time zone the site works in; times are stored in UTC and shown in this zone.</summary>
    public string TimeZone { get; set; } = "UTC";
}
