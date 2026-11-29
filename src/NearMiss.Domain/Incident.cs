namespace NearMiss.Domain;

/// <summary>
/// A safety incident and everything done about it. All changes go through its methods,
/// which enforce the workflow: Reported, then UnderInvestigation, then Closed (and back, by reopening).
/// </summary>
public sealed class Incident
{
    private readonly List<CorrectiveAction> _actions = [];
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

    public DateTimeOffset? ClosedAt { get; private set; }

    public string? ClosingSummary { get; private set; }

    /// <summary>Changes on every update, so the database can detect two people editing at once.</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    public IReadOnlyList<CorrectiveAction> Actions => _actions.AsReadOnly();

    public IReadOnlyList<IncidentEvent> History => _history.AsReadOnly();

    /// <summary>How long the investigation may take before it counts as overdue.</summary>
    public static TimeSpan InvestigationWindowFor(Severity severity) => severity switch
    {
        Severity.Critical => TimeSpan.FromDays(1),
        Severity.High => TimeSpan.FromDays(3),
        Severity.Medium => TimeSpan.FromDays(7),
        Severity.Low => TimeSpan.FromDays(14),
        _ => throw new ArgumentOutOfRangeException(nameof(severity), severity, "Unknown severity."),
    };

    public static Incident Report(IncidentReport report, Actor reporter, DateTimeOffset now)
    {
        if (!Enum.IsDefined(report.Type))
        {
            throw new DomainException("Unknown incident type.");
        }

        if (!Enum.IsDefined(report.Severity))
        {
            throw new DomainException("Unknown severity.");
        }

        if (report.OccurredAt > now)
        {
            throw new DomainException("The incident cannot have happened in the future.");
        }

        var incident = new Incident
        {
            Title = Text.Required(report.Title, "Title", Limits.Title),
            Description = Text.Required(report.Description, "Description", Limits.Description),
            Location = Text.Required(report.Location, "Location", Limits.Location),
            Type = report.Type,
            Severity = report.Severity,
            OccurredAt = report.OccurredAt.ToUniversalTime(),
            ReportedAt = now,
            ReportedById = reporter.Id,
            ReportedByName = reporter.Name,
            Status = IncidentStatus.Reported,
            InvestigationDueAt = now + InvestigationWindowFor(report.Severity),
        };
        incident.Record(IncidentEventKind.Reported, reporter, now);
        return incident;
    }

    /// <summary>
    /// The investigation is late while there is no root cause after the deadline
    /// (a closed incident always has one, so it is never overdue).
    /// </summary>
    public bool IsInvestigationOverdue(DateTimeOffset now) => RootCause is null && now > InvestigationDueAt;

    public void StartInvestigation(Actor investigator, Actor by, DateTimeOffset now)
    {
        if (Status != IncidentStatus.Reported)
        {
            throw new DomainException("Only a newly reported incident can be put under investigation.");
        }

        Status = IncidentStatus.UnderInvestigation;
        InvestigatorId = investigator.Id;
        InvestigatorName = investigator.Name;
        Record(IncidentEventKind.InvestigationStarted, by, now, investigator.Name);
    }

    public void RecordRootCause(string rootCause, Actor by, DateTimeOffset now)
    {
        if (Status != IncidentStatus.UnderInvestigation)
        {
            throw new DomainException("The root cause can only be recorded while the incident is under investigation.");
        }

        RootCause = Text.Required(rootCause, "Root cause", Limits.RootCause);
        Record(IncidentEventKind.RootCauseRecorded, by, now, RootCause);
    }

    public CorrectiveAction AddCorrectiveAction(
        string description, Actor assignee, DateOnly dueDate, Actor by, DateTimeOffset now)
    {
        if (Status != IncidentStatus.UnderInvestigation)
        {
            throw new DomainException("Corrective actions can only be added while the incident is under investigation.");
        }

        if (dueDate < DateOnly.FromDateTime(now.UtcDateTime))
        {
            throw new DomainException("The due date cannot be in the past.");
        }

        var action = new CorrectiveAction(_actions.Count + 1, description, assignee, dueDate, now);
        _actions.Add(action);
        Record(IncidentEventKind.ActionAdded, by, now, action.Description);
        return action;
    }

    public void CompleteAction(Guid actionId, string notes, Actor by, DateTimeOffset now)
    {
        var action = FindChangeableAction(actionId);
        action.Complete(notes, now);
        Record(IncidentEventKind.ActionCompleted, by, now, action.Description);
    }

    public void CancelAction(Guid actionId, string reason, Actor by, DateTimeOffset now)
    {
        var action = FindChangeableAction(actionId);
        action.Cancel(reason);
        Record(IncidentEventKind.ActionCancelled, by, now, $"{action.Description}: {action.CancellationReason}");
    }

    public void Close(string summary, Actor by, DateTimeOffset now)
    {
        if (Status != IncidentStatus.UnderInvestigation)
        {
            throw new DomainException("Only an incident under investigation can be closed.");
        }

        if (RootCause is null)
        {
            throw new DomainException("Record the root cause before closing the incident.");
        }

        var open = _actions.Count(a => a.Status == ActionStatus.Open);
        if (open > 0)
        {
            throw new DomainException(open == 1
                ? "1 corrective action is still open."
                : $"{open} corrective actions are still open.");
        }

        if (Severity >= Severity.High && !_actions.Any(a => a.Status == ActionStatus.Completed))
        {
            throw new DomainException("High and critical incidents need at least one completed corrective action.");
        }

        ClosingSummary = Text.Required(summary, "Closing summary", Limits.Summary);
        ClosedAt = now;
        Status = IncidentStatus.Closed;
        Record(IncidentEventKind.Closed, by, now, ClosingSummary);
    }

    public void Reopen(string reason, Actor by, DateTimeOffset now)
    {
        if (Status != IncidentStatus.Closed)
        {
            throw new DomainException("Only a closed incident can be reopened.");
        }

        var why = Text.Required(reason, "Reason", Limits.Notes);
        Status = IncidentStatus.UnderInvestigation;
        ClosedAt = null;
        ClosingSummary = null;
        Record(IncidentEventKind.Reopened, by, now, why);
    }

    private CorrectiveAction FindChangeableAction(Guid actionId)
    {
        if (Status != IncidentStatus.UnderInvestigation)
        {
            throw new DomainException("Corrective actions can only be changed while the incident is under investigation.");
        }

        return _actions.Find(a => a.Id == actionId)
            ?? throw new DomainException("Corrective action not found.");
    }

    private void Record(IncidentEventKind kind, Actor by, DateTimeOffset now, string? detail = null)
    {
        _history.Add(new IncidentEvent(_history.Count + 1, kind, by, now, detail));
        UpdatedAt = now;
    }
}
