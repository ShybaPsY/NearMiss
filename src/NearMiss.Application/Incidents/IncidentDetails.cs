using NearMiss.Domain;

namespace NearMiss.Application.Incidents;

/// <summary>Everything the incident page shows, including what the current user may do next.</summary>
public sealed record IncidentDetails(
    int Id,
    string Title,
    string Description,
    IncidentType Type,
    Severity Severity,
    string Location,
    DateTimeOffset OccurredAt,
    DateTimeOffset ReportedAt,
    string ReportedByName,
    IncidentStatus Status,
    DateTimeOffset InvestigationDueAt,
    bool InvestigationOverdue,
    string? InvestigatorName,
    string? RootCause,
    DateTimeOffset? ClosedAt,
    string? ClosingSummary,
    IReadOnlyList<ActionDetails> Actions,
    IReadOnlyList<HistoryEntry> History,
    AllowedSteps Can);

public sealed record ActionDetails(
    Guid Id,
    int Number,
    string Description,
    string AssigneeName,
    DateOnly DueDate,
    ActionStatus Status,
    bool Overdue,
    DateTimeOffset? CompletedAt,
    string? CompletionNotes,
    string? CancellationReason,
    bool CanComplete,
    bool CanCancel);

public sealed record HistoryEntry(int Sequence, IncidentEventKind Kind, string ActorName, DateTimeOffset At, string? Detail);

/// <summary>Which workflow steps the current user can take on the incident right now.</summary>
public sealed record AllowedSteps(
    bool StartInvestigation,
    bool RecordRootCause,
    bool AddAction,
    bool Close,
    bool Reopen);
