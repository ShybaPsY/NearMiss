using System.Globalization;
using Microsoft.Extensions.Options;

namespace NearMiss.Web.Setup;

/// <summary>Converts between the UTC times the system stores and the site's local time people read and type.</summary>
public sealed class SiteTime(IOptions<SiteOptions> options, TimeProvider time)
{
    private readonly TimeProvider _time = time;

    public TimeZoneInfo Zone { get; } = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZone);

    public DateTime LocalNow => TimeZoneInfo.ConvertTime(_time.GetUtcNow(), Zone).DateTime;

    public DateOnly Today => DateOnly.FromDateTime(LocalNow);

    /// <summary>A time typed in a form (site time, no offset) as an absolute point in time.</summary>
    public DateTimeOffset FromLocal(DateTime local)
    {
        var unspecified = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        return new DateTimeOffset(unspecified, Zone.GetUtcOffset(unspecified)).ToUniversalTime();
    }

    public string Format(DateTimeOffset value) =>
        TimeZoneInfo.ConvertTime(value, Zone).ToString("MMM d, yyyy HH:mm", CultureInfo.InvariantCulture);

    public static string Format(DateOnly value) => value.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);

    /// <summary>Only the day, in the site's time zone.</summary>
    public string FormatDay(DateTimeOffset value) => Format(DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(value, Zone).DateTime));
}
