using NearMiss.Application.Incidents;
using NearMiss.Domain;
using NearMiss.Testing;

namespace NearMiss.Application.Tests;

public class DetailsTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly Harness _h = new();

    [Fact]
    public async Task The_details_show_the_incident_as_recorded()
    {
        var incident = An.Incident().WithSeverity(Severity.High).UnderInvestigation().WithRootCause("Blind corner")
            .WithAction(ActionStatus.Completed, "Install a mirror")
            .Closed("Mirror installed").Build();
        var id = _h.Incidents.Store(incident);

        var details = await _h.Service.GetDetailsAsync(id, SignedIn.Supervisor, Ct);

        Assert.Equal(id, details.Id);
        Assert.Equal(incident.Title, details.Title);
        Assert.Equal(incident.Description, details.Description);
        Assert.Equal(IncidentType.NearMiss, details.Type);
        Assert.Equal(Severity.High, details.Severity);
        Assert.Equal(incident.Location, details.Location);
        Assert.Equal(incident.OccurredAt, details.OccurredAt);
        Assert.Equal(TestClock.Now, details.ReportedAt);
        Assert.Equal(People.Reporter.Name, details.ReportedByName);
        Assert.Equal(IncidentStatus.Closed, details.Status);
        Assert.Equal(TestClock.Now.AddDays(3), details.InvestigationDueAt);
        Assert.Equal(People.Supervisor.Name, details.InvestigatorName);
        Assert.Equal("Blind corner", details.RootCause);
        Assert.Equal(TestClock.Now, details.ClosedAt);
        Assert.Equal("Mirror installed", details.ClosingSummary);

        var action = Assert.Single(details.Actions);
        Assert.Equal(incident.Actions[0].Id, action.Id);
        Assert.Equal(1, action.Number);
        Assert.Equal("Install a mirror", action.Description);
        Assert.Equal(People.Worker.Name, action.AssigneeName);
        Assert.Equal(ActionStatus.Completed, action.Status);
        Assert.Equal(TestClock.Now, action.CompletedAt);
        Assert.Equal("Mirror installed and checked", action.CompletionNotes);
        Assert.Null(action.CancellationReason);
    }

    [Fact]
    public async Task The_history_is_listed_in_order()
    {
        var id = _h.Incidents.Store(An.Incident().UnderInvestigation().WithRootCause().Build());

        var details = await _h.Service.GetDetailsAsync(id, SignedIn.Supervisor, Ct);

        Assert.Equal([1, 2, 3], details.History.Select(e => e.Sequence));
        Assert.Equal(
            [IncidentEventKind.Reported, IncidentEventKind.InvestigationStarted, IncidentEventKind.RootCauseRecorded],
            details.History.Select(e => e.Kind));
        Assert.Equal(People.Reporter.Name, details.History[0].ActorName);
        Assert.Equal(People.Supervisor.Name, details.History[1].Detail);
    }

    [Fact]
    public async Task Overdue_investigations_and_actions_are_flagged_using_the_current_time()
    {
        var id = _h.Incidents.Store(An.Incident().WithSeverity(Severity.Critical).UnderInvestigation()
            .WithAction(dueDate: TestClock.Today).Build());
        _h.Time.Advance(TimeSpan.FromDays(2));

        var details = await _h.Service.GetDetailsAsync(id, SignedIn.Supervisor, Ct);

        Assert.True(details.InvestigationOverdue);
        Assert.True(details.Actions[0].Overdue);
    }

    [Fact]
    public async Task Nothing_is_overdue_before_the_deadlines()
    {
        var id = _h.Incidents.Store(An.Incident().UnderInvestigation().WithAction(dueDate: TestClock.Today).Build());

        var details = await _h.Service.GetDetailsAsync(id, SignedIn.Supervisor, Ct);

        Assert.False(details.InvestigationOverdue);
        Assert.False(details.Actions[0].Overdue);
    }

    [Fact]
    public async Task The_reporter_sees_their_own_incident()
    {
        var id = _h.Incidents.Store(An.Incident().ReportedBy(People.Reporter).Build());

        var details = await _h.Service.GetDetailsAsync(id, SignedIn.Reporter, Ct);

        Assert.Equal(id, details.Id);
    }

    [Fact]
    public async Task An_assignee_sees_the_incident_of_their_action()
    {
        var id = _h.Incidents.Store(An.Incident().UnderInvestigation().WithAction(assignee: People.Worker).Build());

        var details = await _h.Service.GetDetailsAsync(id, SignedIn.Worker, Ct);

        Assert.True(details.Actions[0].CanComplete);
        Assert.False(details.Actions[0].CanCancel);
    }

    [Fact]
    public async Task Other_reporters_are_told_the_incident_does_not_exist()
    {
        var id = _h.Incidents.Store(An.Incident().ReportedBy(People.Reporter).Build());

        var error = await Assert.ThrowsAsync<NotFoundException>(
            () => _h.Service.GetDetailsAsync(id, SignedIn.Worker, Ct));

        Assert.Equal($"Incident {id} not found.", error.Message);
    }

    [Fact]
    public async Task An_unknown_incident_is_not_found()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _h.Service.GetDetailsAsync(7, SignedIn.Admin, Ct));
    }

    [Fact]
    public async Task A_manager_may_start_the_investigation_of_a_new_report()
    {
        var id = _h.Incidents.Store(An.Incident().Build());

        var can = (await _h.Service.GetDetailsAsync(id, SignedIn.Supervisor, Ct)).Can;

        Assert.Equal(new AllowedSteps(
            StartInvestigation: true, RecordRootCause: false, AddAction: false, Close: false, Reopen: false), can);
    }

    [Fact]
    public async Task A_manager_may_work_on_an_investigation()
    {
        var id = _h.Incidents.Store(An.Incident().UnderInvestigation().WithAction().Build());

        var details = await _h.Service.GetDetailsAsync(id, SignedIn.Admin, Ct);

        Assert.Equal(new AllowedSteps(
            StartInvestigation: false, RecordRootCause: true, AddAction: true, Close: true, Reopen: false), details.Can);
        Assert.True(details.Actions[0].CanComplete);
        Assert.True(details.Actions[0].CanCancel);
    }

    [Fact]
    public async Task A_manager_may_reopen_a_closed_incident_and_nothing_else()
    {
        var id = _h.Incidents.Store(An.Incident().UnderInvestigation().WithRootCause()
            .WithAction(ActionStatus.Completed).Closed().Build());

        var details = await _h.Service.GetDetailsAsync(id, SignedIn.Supervisor, Ct);

        Assert.Equal(new AllowedSteps(
            StartInvestigation: false, RecordRootCause: false, AddAction: false, Close: false, Reopen: true), details.Can);
        Assert.False(details.Actions[0].CanComplete);
        Assert.False(details.Actions[0].CanCancel);
    }

    [Fact]
    public async Task A_reporter_may_not_take_any_workflow_step()
    {
        var id = _h.Incidents.Store(An.Incident().UnderInvestigation().Build());

        var can = (await _h.Service.GetDetailsAsync(id, SignedIn.Reporter, Ct)).Can;

        Assert.Equal(new AllowedSteps(false, false, false, false, false), can);
    }
}
