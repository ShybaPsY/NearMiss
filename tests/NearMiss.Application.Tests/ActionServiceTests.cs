using NearMiss.Application.Incidents;
using NearMiss.Domain;
using NearMiss.Testing;

namespace NearMiss.Application.Tests;

public class ActionServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly Harness _h = new();

    [Fact]
    public async Task A_supervisor_adds_an_action_for_a_worker()
    {
        var id = _h.Incidents.Store(An.Incident().UnderInvestigation().Build());
        var request = new NewAction("Paint a crossing", People.Worker.Id, TestClock.Today.AddDays(3));

        var actionId = await _h.Service.AddActionAsync(id, request, SignedIn.Supervisor, Ct);

        var action = Assert.Single(_h.Incidents.All.Single().Actions);
        Assert.Equal(actionId, action.Id);
        Assert.Equal(People.Worker.Name, action.AssigneeName);
        Assert.Equal(TestClock.Today.AddDays(3), action.DueDate);
        Assert.Equal(1, _h.Incidents.SaveCount);
    }

    [Fact]
    public async Task The_assignee_must_have_an_active_account()
    {
        var id = _h.Incidents.Store(An.Incident().UnderInvestigation().Build());
        _h.Users.Deactivate(People.Worker.Id);
        var request = new NewAction("Paint a crossing", People.Worker.Id, TestClock.Today);

        var error = await Assert.ThrowsAsync<DomainException>(
            () => _h.Service.AddActionAsync(id, request, SignedIn.Supervisor, Ct));

        Assert.Equal("Assignee not found.", error.Message);
    }

    [Fact]
    public async Task A_reporter_cannot_add_actions()
    {
        var id = _h.Incidents.Store(An.Incident().UnderInvestigation().Build());
        var request = new NewAction("Paint a crossing", People.Worker.Id, TestClock.Today);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => _h.Service.AddActionAsync(id, request, SignedIn.Reporter, Ct));
    }

    [Fact]
    public async Task The_assignee_completes_their_action()
    {
        var (id, actionId) = IncidentWithActionFor(People.Worker);

        await _h.Service.CompleteActionAsync(id, actionId, "Done, photo attached", SignedIn.Worker, Ct);

        Assert.Equal(ActionStatus.Completed, _h.Incidents.All.Single().Actions[0].Status);
        Assert.Equal(1, _h.Incidents.SaveCount);
    }

    [Fact]
    public async Task A_manager_can_complete_any_action()
    {
        var (id, actionId) = IncidentWithActionFor(People.Worker);

        await _h.Service.CompleteActionAsync(id, actionId, "Checked on site", SignedIn.Admin, Ct);

        Assert.Equal(ActionStatus.Completed, _h.Incidents.All.Single().Actions[0].Status);
    }

    [Fact]
    public async Task Someone_else_cannot_complete_an_action()
    {
        var (id, actionId) = IncidentWithActionFor(People.Worker);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => _h.Service.CompleteActionAsync(id, actionId, "Done", SignedIn.Reporter, Ct));

        Assert.Equal(0, _h.Incidents.SaveCount);
    }

    [Fact]
    public async Task Completing_an_unknown_action_is_not_found()
    {
        var (id, _) = IncidentWithActionFor(People.Worker);

        var error = await Assert.ThrowsAsync<NotFoundException>(
            () => _h.Service.CompleteActionAsync(id, Guid.NewGuid(), "Done", SignedIn.Supervisor, Ct));

        Assert.Equal("Corrective action not found.", error.Message);
    }

    [Fact]
    public async Task A_supervisor_cancels_an_action()
    {
        var (id, actionId) = IncidentWithActionFor(People.Worker);

        await _h.Service.CancelActionAsync(id, actionId, "Duplicate", SignedIn.Supervisor, Ct);

        Assert.Equal(ActionStatus.Cancelled, _h.Incidents.All.Single().Actions[0].Status);
        Assert.Equal(1, _h.Incidents.SaveCount);
    }

    [Fact]
    public async Task The_assignee_cannot_cancel_their_action()
    {
        var (id, actionId) = IncidentWithActionFor(People.Worker);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => _h.Service.CancelActionAsync(id, actionId, "Too much work", SignedIn.Worker, Ct));
    }

    private (int IncidentId, Guid ActionId) IncidentWithActionFor(Domain.Actor assignee)
    {
        var incident = An.Incident().UnderInvestigation().WithAction(assignee: assignee).Build();
        return (_h.Incidents.Store(incident), incident.Actions[0].Id);
    }
}
