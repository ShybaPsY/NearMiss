namespace NearMiss.Domain;

/// <summary>What the person reporting an incident fills in.</summary>
public sealed record IncidentReport(
    string Title,
    string Description,
    IncidentType Type,
    Severity Severity,
    string Location,
    DateTimeOffset OccurredAt);
