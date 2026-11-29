namespace NearMiss.Domain;

/// <summary>Something a person must do, by a date, so the incident does not happen again.</summary>
public sealed class CorrectiveAction
{
    private CorrectiveAction()
    {
    }

    internal CorrectiveAction(string description, Actor assignee, DateOnly dueDate, DateTimeOffset now) =>
        throw new NotImplementedException();

    public Guid Id { get; private set; }

    public int IncidentId { get; private set; }

    public string Description { get; private set; } = string.Empty;

    public string AssigneeId { get; private set; } = string.Empty;

    public string AssigneeName { get; private set; } = string.Empty;

    public DateOnly DueDate { get; private set; }

    public ActionStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? CompletedAt { get; private set; }

    public string? CompletionNotes { get; private set; }

    public string? CancellationReason { get; private set; }

    public bool IsOverdue(DateOnly today) => throw new NotImplementedException();
}
