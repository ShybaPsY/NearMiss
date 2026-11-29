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

public sealed class RateLimitingOptions
{
    /// <summary>Sign-in attempts allowed per client address per minute, on top of the per-account lockout.</summary>
    public int SignInPerMinute { get; set; } = 10;
}

public sealed class ReverseProxyOptions
{
    /// <summary>
    /// Trust X-Forwarded-For and X-Forwarded-Proto. Turn on only when the app can be reached
    /// solely through a proxy that sets them (for example a platform's TLS terminator);
    /// otherwise clients could fake their address and scheme.
    /// </summary>
    public bool Enabled { get; set; }
}

public sealed class SiteOptions
{
    /// <summary>IANA time zone the site works in; times are stored in UTC and shown in this zone.</summary>
    public string TimeZone { get; set; } = "UTC";
}
