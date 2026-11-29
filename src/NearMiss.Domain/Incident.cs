namespace NearMiss.Domain;

/// <summary>
/// A safety incident and everything done about it. All changes go through its methods,
/// which enforce the workflow: Reported, then UnderInvestigation, then Closed (and back, by reopening).
/// </summary>
public sealed class Incident
{
    private readonly List<IncidentEvent> _history = [];

    private Incident()
    {
    }

    public int Id { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public IncidentType Type { get; private set; }

    public Severity Severity { get; private set; }

    public string Location { get; private set; } = string.Empty;

    public DateTimeOffset OccurredAt { get; private set; }

    public DateTimeOffset ReportedAt { get; private set; }

    public string ReportedById { get; private set; } = string.Empty;

    public string ReportedByName { get; private set; } = string.Empty;

    public IncidentStatus Status { get; private set; }

    public DateTimeOffset InvestigationDueAt { get; private set; }

    public string? InvestigatorId { get; private set; }

    public string? InvestigatorName { get; private set; }

    public string? RootCause { get; private set; }

    /// <summary>Changes on every update, so the database can detect two people editing at once.</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    public IReadOnlyList<IncidentEvent> History => _history.AsReadOnly();

    /// <summary>How long the investigation may take before it counts as overdue.</summary>
    public static TimeSpan InvestigationWindowFor(Severity severity) => throw new NotImplementedException();

    public static Incident Report(IncidentReport report, Actor reporter, DateTimeOffset now) =>
        throw new NotImplementedException();

    public bool IsInvestigationOverdue(DateTimeOffset now) => throw new NotImplementedException();

    public void StartInvestigation(Actor investigator, Actor by, DateTimeOffset now) =>
        throw new NotImplementedException();

    public void RecordRootCause(string rootCause, Actor by, DateTimeOffset now) =>
        throw new NotImplementedException();
}
