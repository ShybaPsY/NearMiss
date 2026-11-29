using NearMiss.Domain;

namespace NearMiss.Application.Incidents;

public enum IncidentSort
{
    Newest,
    Oldest,
    Severity,
}

/// <summary>The filters of the incident list, as they come from the query string.</summary>
public sealed record IncidentSearch
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
    public const int MaxTextLength = 100;

    public IncidentStatus? Status { get; init; }

    public Severity? Severity { get; init; }

    public IncidentType? Type { get; init; }

    /// <summary>Matches the title or the location.</summary>
    public string? Text { get; init; }

    /// <summary>First day (inclusive) the incident may have happened, in UTC.</summary>
    public DateOnly? From { get; init; }

    /// <summary>Last day (inclusive) the incident may have happened, in UTC.</summary>
    public DateOnly? To { get; init; }

    public bool OverdueOnly { get; init; }

    public IncidentSort Sort { get; init; }

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = DefaultPageSize;

    /// <summary>Brings values typed into the address bar back into a sensible range.</summary>
    public IncidentSearch Normalize()
    {
        var text = Text?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            text = null;
        }
        else if (text.Length > MaxTextLength)
        {
            text = text[..MaxTextLength];
        }

        var (from, to) = From > To ? (To, From) : (From, To);

        return this with
        {
            Text = text,
            From = from,
            To = to,
            Page = Math.Max(1, Page),
            PageSize = PageSize < 1 ? DefaultPageSize : Math.Min(PageSize, MaxPageSize),
        };
    }
}
