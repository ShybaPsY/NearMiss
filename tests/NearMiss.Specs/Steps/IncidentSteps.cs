using NearMiss.Application;
using NearMiss.Application.Incidents;
using NearMiss.Application.Users;
using NearMiss.Domain;
using NearMiss.Testing;
using Reqnroll;

namespace NearMiss.Specs.Steps;

[Binding]
public sealed class IncidentSteps(World world)
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    private IncidentService Service => world.Harness.Service;

    [Given(@"^I am signed in as (.+)$")]
    public void SignIn(CurrentUser user) => world.User = user;

    [Given(@"^(.+) reported an incident of (\w+) severity$")]
    public async Task Reported(CurrentUser reporter, Severity severity)
    {
        var report = An.Incident().WithSeverity(severity).ReportedBy(reporter.AsActor()).Report;
        world.IncidentId = await Service.ReportAsync(report, reporter, Ct);
    }

    [When(@"^I report a near miss of (\w+) severity titled ""(.*)""$")]
    public async Task Report(Severity severity, string title) =>
        world.IncidentId = await Service.ReportAsync(NearMiss(severity, title), world.User, Ct);

    [When(@"^I try to report a near miss of (\w+) severity titled ""(.*)""$")]
    public Task TryReport(Severity severity, string title) =>
        world.Try(() => Service.ReportAsync(NearMiss(severity, title), world.User, Ct));

    [Given(@"^the investigation was started by (.+)$")]
    public Task InvestigationStarted(CurrentUser supervisor) =>
        Service.StartInvestigationAsync(world.IncidentId, supervisor.Id, supervisor, Ct);

    [When(@"^I start the investigation with (.+) as investigator$")]
    public Task StartInvestigation(CurrentUser investigator) =>
        Service.StartInvestigationAsync(world.IncidentId, investigator.Id, world.User, Ct);

    [When(@"^I try to start the investigation with (.+) as investigator$")]
    public Task TryStartInvestigation(CurrentUser investigator) =>
        world.Try(() => Service.StartInvestigationAsync(world.IncidentId, investigator.Id, world.User, Ct));

    [Given(@"^the root cause ""(.*)"" was recorded$")]
    public Task RootCauseRecorded(string rootCause) =>
        Service.RecordRootCauseAsync(world.IncidentId, rootCause, SignedIn.Supervisor, Ct);

    [When(@"^I record the root cause ""(.*)""$")]
    public Task RecordRootCause(string rootCause) =>
        Service.RecordRootCauseAsync(world.IncidentId, rootCause, world.User, Ct);

    [Given(@"^(.+?) asked (.+?) to ""(.*)"" within (\d+) days$")]
    public async Task ActionAdded(CurrentUser supervisor, CurrentUser assignee, string description, int days)
    {
        var action = new NewAction(description, assignee.Id, world.Today.AddDays(days));
        world.ActionId = await Service.AddActionAsync(world.IncidentId, action, supervisor, Ct);
    }

    [Given(@"^I complete the action with ""(.*)""$")]
    [When(@"^I complete the action with ""(.*)""$")]
    public Task CompleteAction(string notes) =>
        Service.CompleteActionAsync(world.IncidentId, world.ActionId, notes, world.User, Ct);

    [When(@"^I try to complete the action with ""(.*)""$")]
    public Task TryCompleteAction(string notes) =>
        world.Try(() => Service.CompleteActionAsync(world.IncidentId, world.ActionId, notes, world.User, Ct));

    [Given(@"^I cancel the action because ""(.*)""$")]
    public Task CancelAction(string reason) =>
        Service.CancelActionAsync(world.IncidentId, world.ActionId, reason, world.User, Ct);

    [Given(@"^I close the incident with ""(.*)""$")]
    [When(@"^I close the incident with ""(.*)""$")]
    public Task Close(string summary) => Service.CloseAsync(world.IncidentId, summary, world.User, Ct);

    [When(@"^I try to close the incident with ""(.*)""$")]
    public Task TryClose(string summary) =>
        world.Try(() => Service.CloseAsync(world.IncidentId, summary, world.User, Ct));

    [When(@"^I reopen the incident because ""(.*)""$")]
    public Task Reopen(string reason) => Service.ReopenAsync(world.IncidentId, reason, world.User, Ct);

    [When(@"^(\d+) days pass$")]
    public void DaysPass(int days) => world.Harness.Time.Advance(TimeSpan.FromDays(days));

    [Then(@"^the incident is (reported|under investigation|closed)$")]
    public void IncidentIs(string status) =>
        Assert.Equal(Enum.Parse<IncidentStatus>(status.Replace(" ", ""), ignoreCase: true), world.Incident.Status);

    [Then(@"^its investigation is due in (\d+) days$")]
    public void InvestigationDue(int days) =>
        Assert.Equal(world.Incident.ReportedAt.AddDays(days), world.Incident.InvestigationDueAt);

    [Then(@"^the investigation is (overdue|not overdue)$")]
    public async Task InvestigationOverdue(string state)
    {
        var details = await Service.GetDetailsAsync(world.IncidentId, SignedIn.Supervisor, Ct);
        Assert.Equal(state == "overdue", details.InvestigationOverdue);
    }

    [Then(@"^the action is overdue$")]
    public async Task ActionOverdue()
    {
        var details = await Service.GetDetailsAsync(world.IncidentId, SignedIn.Supervisor, Ct);
        Assert.True(details.Actions.Single(a => a.Id == world.ActionId).Overdue);
    }

    [Then(@"^the history shows ""(.*)"" by (.+)$")]
    public void HistoryShows(string what, CurrentUser actor)
    {
        var kind = Enum.Parse<IncidentEventKind>(what.Replace(" ", ""), ignoreCase: true);
        Assert.Contains(world.Incident.History, e => e.Kind == kind && e.ActorName == actor.Name);
    }

    [Then(@"^I am told ""(.*)""$")]
    public void ToldWhy(string message)
    {
        Assert.NotNull(world.Error);
        Assert.Equal(message, world.Error.Message);
    }

    [Then(@"^I am told I am not allowed to do that$")]
    public void ToldNotAllowed() => Assert.IsType<ForbiddenException>(world.Error);

    [Then(@"^nothing is saved$")]
    public void NothingSaved()
    {
        Assert.Empty(world.Harness.Incidents.All);
        Assert.Equal(0, world.Harness.Incidents.SaveCount);
    }

    private static IncidentReport NearMiss(Severity severity, string title) =>
        An.Incident().WithType(IncidentType.NearMiss).WithSeverity(severity).WithTitle(title).Report;
}
