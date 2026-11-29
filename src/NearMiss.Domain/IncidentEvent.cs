namespace NearMiss.Domain;

/// <summary>One entry of an incident's history: what happened, who did it and when.</summary>
public sealed class IncidentEvent
{
    private IncidentEvent()
    {
    }

    internal IncidentEvent(int sequence, IncidentEventKind kind, Actor by, DateTimeOffset at, string? detail)
    {
        Id = Guid.CreateVersion7(at);
        Sequence = sequence;
        Kind = kind;
        ActorId = by.Id;
        ActorName = by.Name;
        At = at;
        Detail = detail;
    }

    public Guid Id { get; private set; }

    /// <summary>1 for the first entry of an incident, 2 for the next, and so on.</summary>
    public int Sequence { get; private set; }

    public IncidentEventKind Kind { get; private set; }

    public string ActorId { get; private set; } = string.Empty;

    public string ActorName { get; private set; } = string.Empty;

    public DateTimeOffset At { get; private set; }

    public string? Detail { get; private set; }
}
