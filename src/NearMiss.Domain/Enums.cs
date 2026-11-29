namespace NearMiss.Domain;

public enum IncidentType
{
    NearMiss,
    Injury,
    PropertyDamage,
    Environmental,
    UnsafeCondition,
}

public enum Severity
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4,
}

public enum IncidentStatus
{
    Reported,
    UnderInvestigation,
    Closed,
}

public enum ActionStatus
{
    Open,
    Completed,
    Cancelled,
}

public enum IncidentEventKind
{
    Reported,
    InvestigationStarted,
    RootCauseRecorded,
    ActionAdded,
    ActionCompleted,
    ActionCancelled,
    Closed,
    Reopened,
}
