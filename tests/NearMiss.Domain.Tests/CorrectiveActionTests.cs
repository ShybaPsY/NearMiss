using NearMiss.Domain;
using NearMiss.Testing;

namespace NearMiss.Domain.Tests;

public class CorrectiveActionTests
{
    private static readonly DateTimeOffset Now = TestClock.Now;
    private static readonly DateOnly Today = TestClock.Today;

    [Fact]
    public void An_added_action_is_open_and_assigned()
    {
        var incident = An.Incident().UnderInvestigation().Build();
        var later = Now.AddHours(3);

        var action = incident.AddCorrectiveAction(
            "  Paint a crossing on the floor ", People.Worker, Today.AddDays(5), People.Supervisor, later);

        Assert.Same(action, Assert.Single(incident.Actions));
        Assert.NotEqual(Guid.Empty, action.Id);
        Assert.Equal("Paint a crossing on the floor", action.Description);
        Assert.Equal(People.Worker.Id, action.AssigneeId);
        Assert.Equal(People.Worker.Name, action.AssigneeName);
        Assert.Equal(Today.AddDays(5), action.DueDate);
        Assert.Equal(ActionStatus.Open, action.Status);
        Assert.Equal(later, action.CreatedAt);
        Assert.Null(action.CompletedAt);
        Assert.Equal(later, incident.UpdatedAt);
    }

    [Fact]
    public void Adding_an_action_is_recorded()
    {
        var incident = An.Incident().UnderInvestigation().Build();

        incident.AddCorrectiveAction("Paint a crossing", People.Worker, Today, People.Supervisor, Now);

        var entry = incident.History[^1];
        Assert.Equal(IncidentEventKind.ActionAdded, entry.Kind);
        Assert.Equal("Paint a crossing", entry.Detail);
    }

    [Fact]
    public void Each_action_gets_its_own_id_and_number()
    {
        var incident = An.Incident().UnderInvestigation().WithAction().WithAction().Build();

        Assert.NotEqual(incident.Actions[0].Id, incident.Actions[1].Id);
        Assert.Equal([1, 2], incident.Actions.Select(a => a.Number));
    }

    [Fact]
    public void Actions_are_added_only_during_the_investigation()
    {
        var incident = An.Incident().Build();

        var error = Assert.Throws<DomainException>(
            () => incident.AddCorrectiveAction("Anything", People.Worker, Today, People.Supervisor, Now));

        Assert.Equal("Corrective actions can only be added while the incident is under investigation.", error.Message);
    }

    [Fact]
    public void The_due_date_cannot_be_in_the_past()
    {
        var incident = An.Incident().UnderInvestigation().Build();

        incident.AddCorrectiveAction("Due today is fine", People.Worker, Today, People.Supervisor, Now);
        var error = Assert.Throws<DomainException>(() => incident.AddCorrectiveAction(
            "Due yesterday", People.Worker, Today.AddDays(-1), People.Supervisor, Now));

        Assert.Equal("The due date cannot be in the past.", error.Message);
    }

    [Theory]
    [InlineData("", "Action is required.")]
    [InlineData(" ", "Action is required.")]
    public void An_action_needs_a_description(string description, string message)
    {
        var incident = An.Incident().UnderInvestigation().Build();

        var error = Assert.Throws<DomainException>(
            () => incident.AddCorrectiveAction(description, People.Worker, Today, People.Supervisor, Now));

        Assert.Equal(message, error.Message);
    }

    [Fact]
    public void An_action_description_has_a_maximum_length()
    {
        var incident = An.Incident().UnderInvestigation().Build();
        var tooLong = new string('x', Limits.ActionDescription + 1);

        var error = Assert.Throws<DomainException>(
            () => incident.AddCorrectiveAction(tooLong, People.Worker, Today, People.Supervisor, Now));

        Assert.Equal($"Action must be at most {Limits.ActionDescription} characters.", error.Message);
    }

    [Fact]
    public void Completing_an_action_records_the_notes_and_time()
    {
        var incident = An.Incident().UnderInvestigation().WithAction().Build();
        var action = incident.Actions[0];
        var later = Now.AddDays(2);

        incident.CompleteAction(action.Id, " Mirror installed, photo attached ", People.Worker, later);

        Assert.Equal(ActionStatus.Completed, action.Status);
        Assert.Equal(later, action.CompletedAt);
        Assert.Equal("Mirror installed, photo attached", action.CompletionNotes);
        Assert.Equal(later, incident.UpdatedAt);
        var entry = incident.History[^1];
        Assert.Equal(IncidentEventKind.ActionCompleted, entry.Kind);
        Assert.Equal(People.Worker.Id, entry.ActorId);
        Assert.Equal(action.Description, entry.Detail);
    }

    [Fact]
    public void Completing_an_action_needs_notes()
    {
        var incident = An.Incident().UnderInvestigation().WithAction().Build();

        var error = Assert.Throws<DomainException>(
            () => incident.CompleteAction(incident.Actions[0].Id, "  ", People.Worker, Now));

        Assert.Equal("Completion notes are required.", error.Message);
    }

    [Theory]
    [InlineData(ActionStatus.Completed)]
    [InlineData(ActionStatus.Cancelled)]
    public void Only_an_open_action_can_be_completed(ActionStatus status)
    {
        var incident = An.Incident().UnderInvestigation().WithAction(status).Build();

        var error = Assert.Throws<DomainException>(
            () => incident.CompleteAction(incident.Actions[0].Id, "Done again", People.Worker, Now));

        Assert.Equal("Only an open corrective action can be completed.", error.Message);
    }

    [Fact]
    public void Cancelling_an_action_records_the_reason()
    {
        var incident = An.Incident().UnderInvestigation().WithAction().Build();
        var action = incident.Actions[0];

        incident.CancelAction(action.Id, " Duplicate of another action ", People.Supervisor, Now);

        Assert.Equal(ActionStatus.Cancelled, action.Status);
        Assert.Equal("Duplicate of another action", action.CancellationReason);
        Assert.Null(action.CompletedAt);
        var entry = incident.History[^1];
        Assert.Equal(IncidentEventKind.ActionCancelled, entry.Kind);
        Assert.Equal($"{action.Description}: Duplicate of another action", entry.Detail);
    }

    [Fact]
    public void Cancelling_an_action_needs_a_reason()
    {
        var incident = An.Incident().UnderInvestigation().WithAction().Build();

        var error = Assert.Throws<DomainException>(
            () => incident.CancelAction(incident.Actions[0].Id, "", People.Supervisor, Now));

        Assert.Equal("Reason is required.", error.Message);
    }

    [Theory]
    [InlineData(ActionStatus.Completed)]
    [InlineData(ActionStatus.Cancelled)]
    public void Only_an_open_action_can_be_cancelled(ActionStatus status)
    {
        var incident = An.Incident().UnderInvestigation().WithAction(status).Build();

        var error = Assert.Throws<DomainException>(
            () => incident.CancelAction(incident.Actions[0].Id, "No longer needed", People.Supervisor, Now));

        Assert.Equal("Only an open corrective action can be cancelled.", error.Message);
    }

    [Fact]
    public void An_unknown_action_is_reported()
    {
        var incident = An.Incident().UnderInvestigation().WithAction().Build();

        var complete = Assert.Throws<DomainException>(
            () => incident.CompleteAction(Guid.NewGuid(), "Done", People.Worker, Now));
        var cancel = Assert.Throws<DomainException>(
            () => incident.CancelAction(Guid.NewGuid(), "Not needed", People.Supervisor, Now));

        Assert.Equal("Corrective action not found.", complete.Message);
        Assert.Equal("Corrective action not found.", cancel.Message);
    }

    [Fact]
    public void Actions_of_a_closed_incident_cannot_change()
    {
        var incident = An.Incident().UnderInvestigation().WithRootCause().WithAction(ActionStatus.Completed).Closed().Build();
        var actionId = incident.Actions[0].Id;

        var complete = Assert.Throws<DomainException>(
            () => incident.CompleteAction(actionId, "Done", People.Worker, Now));
        var cancel = Assert.Throws<DomainException>(
            () => incident.CancelAction(actionId, "Not needed", People.Supervisor, Now));

        const string message = "Corrective actions can only be changed while the incident is under investigation.";
        Assert.Equal(message, complete.Message);
        Assert.Equal(message, cancel.Message);
    }

    [Fact]
    public void An_open_action_is_overdue_only_after_its_due_date()
    {
        var incident = An.Incident().UnderInvestigation().WithAction(dueDate: Today.AddDays(3)).Build();
        var action = incident.Actions[0];

        Assert.False(action.IsOverdue(Today.AddDays(3)));
        Assert.True(action.IsOverdue(Today.AddDays(4)));
    }

    [Theory]
    [InlineData(ActionStatus.Completed)]
    [InlineData(ActionStatus.Cancelled)]
    public void A_finished_action_is_never_overdue(ActionStatus status)
    {
        var incident = An.Incident().UnderInvestigation().WithAction(status, dueDate: Today).Build();

        Assert.False(incident.Actions[0].IsOverdue(Today.AddDays(30)));
    }
}
