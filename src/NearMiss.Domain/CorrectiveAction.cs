namespace NearMiss.Domain;

/// <summary>Something a person must do, by a date, so the incident does not happen again.</summary>
public sealed class CorrectiveAction
{
    private CorrectiveAction()
    {
    }

    internal CorrectiveAction(int number, string description, Actor assignee, DateOnly dueDate, DateTimeOffset now)
    {
        Id = Guid.CreateVersion7(now);
        Number = number;
        Description = Text.Required(description, "Action", Limits.ActionDescription);
        AssigneeId = assignee.Id;
        AssigneeName = assignee.Name;
        DueDate = dueDate;
        Status = ActionStatus.Open;
        CreatedAt = now;
    }

    public Guid Id { get; private set; }

    public int IncidentId { get; private set; }

    /// <summary>1 for the first action of an incident, 2 for the next, and so on.</summary>
    public int Number { get; private set; }

    public string Description { get; private set; } = string.Empty;

    public string AssigneeId { get; private set; } = string.Empty;

    public string AssigneeName { get; private set; } = string.Empty;

    public DateOnly DueDate { get; private set; }

    public ActionStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? CompletedAt { get; private set; }

    public string? CompletionNotes { get; private set; }

    public string? CancellationReason { get; private set; }

    public bool IsOverdue(DateOnly today) => Status == ActionStatus.Open && today > DueDate;

    internal void Complete(string notes, DateTimeOffset now)
    {
        if (Status != ActionStatus.Open)
        {
            throw new DomainException("Only an open corrective action can be completed.");
        }

        CompletionNotes = Text.Required(
            notes, "Completion notes", Limits.Notes, "Completion notes are required.");
        CompletedAt = now;
        Status = ActionStatus.Completed;
    }

    internal void Cancel(string reason)
    {
        if (Status != ActionStatus.Open)
        {
            throw new DomainException("Only an open corrective action can be cancelled.");
        }

        CancellationReason = Text.Required(reason, "Reason", Limits.Notes);
        Status = ActionStatus.Cancelled;
    }
}
