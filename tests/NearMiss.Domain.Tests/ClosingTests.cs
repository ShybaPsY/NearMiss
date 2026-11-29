using NearMiss.Domain;
using NearMiss.Testing;

namespace NearMiss.Domain.Tests;

public class ClosingTests
{
    private static readonly DateTimeOffset Now = TestClock.Now;

    [Fact]
    public void Closing_records_the_summary_and_time()
    {
        var incident = An.Incident().UnderInvestigation().WithRootCause().Build();
        var later = Now.AddDays(1);

        incident.Close("  Mirror installed; drivers briefed. ", People.Supervisor, later);

        Assert.Equal(IncidentStatus.Closed, incident.Status);
        Assert.Equal(later, incident.ClosedAt);
        Assert.Equal("Mirror installed; drivers briefed.", incident.ClosingSummary);
        Assert.Equal(later, incident.UpdatedAt);
        var entry = incident.History[^1];
        Assert.Equal(IncidentEventKind.Closed, entry.Kind);
        Assert.Equal("Mirror installed; drivers briefed.", entry.Detail);
    }

    [Fact]
    public void Closing_needs_a_summary()
    {
        var incident = An.Incident().UnderInvestigation().WithRootCause().Build();

        var error = Assert.Throws<DomainException>(() => incident.Close(" ", People.Supervisor, Now));

        Assert.Equal("Closing summary is required.", error.Message);
    }

    [Fact]
    public void Closing_needs_the_root_cause()
    {
        var incident = An.Incident().UnderInvestigation().Build();

        var error = Assert.Throws<DomainException>(() => incident.Close("Done", People.Supervisor, Now));

        Assert.Equal("Record the root cause before closing the incident.", error.Message);
    }

    [Fact]
    public void Closing_waits_for_an_open_action()
    {
        var incident = An.Incident().UnderInvestigation().WithRootCause().WithAction().Build();

        var error = Assert.Throws<DomainException>(() => incident.Close("Done", People.Supervisor, Now));

        Assert.Equal("1 corrective action is still open.", error.Message);
    }

    [Fact]
    public void Closing_waits_for_every_open_action()
    {
        var incident = An.Incident().UnderInvestigation().WithRootCause()
            .WithAction().WithAction(ActionStatus.Completed).WithAction().Build();

        var error = Assert.Throws<DomainException>(() => incident.Close("Done", People.Supervisor, Now));

        Assert.Equal("2 corrective actions are still open.", error.Message);
    }

    [Fact]
    public void Cancelled_actions_do_not_hold_the_closing()
    {
        var incident = An.Incident().UnderInvestigation().WithRootCause().WithAction(ActionStatus.Cancelled).Build();

        incident.Close("Handled by training instead", People.Supervisor, Now);

        Assert.Equal(IncidentStatus.Closed, incident.Status);
    }

    [Theory]
    [InlineData(Severity.High)]
    [InlineData(Severity.Critical)]
    public void Serious_incidents_need_a_completed_action(Severity severity)
    {
        var incident = An.Incident().WithSeverity(severity).UnderInvestigation().WithRootCause()
            .WithAction(ActionStatus.Cancelled).Build();

        var error = Assert.Throws<DomainException>(() => incident.Close("Done", People.Supervisor, Now));

        Assert.Equal("High and critical incidents need at least one completed corrective action.", error.Message);
    }

    [Theory]
    [InlineData(Severity.High)]
    [InlineData(Severity.Critical)]
    public void Serious_incidents_close_once_an_action_is_completed(Severity severity)
    {
        var incident = An.Incident().WithSeverity(severity).UnderInvestigation().WithRootCause()
            .WithAction(ActionStatus.Completed).Build();

        incident.Close("Done", People.Supervisor, Now);

        Assert.Equal(IncidentStatus.Closed, incident.Status);
    }

    [Theory]
    [InlineData(Severity.Low)]
    [InlineData(Severity.Medium)]
    public void Minor_incidents_can_close_without_actions(Severity severity)
    {
        var incident = An.Incident().WithSeverity(severity).UnderInvestigation().WithRootCause().Build();

        incident.Close("Discussed at the morning briefing", People.Supervisor, Now);

        Assert.Equal(IncidentStatus.Closed, incident.Status);
    }

    [Fact]
    public void A_reported_incident_cannot_be_closed()
    {
        var incident = An.Incident().Build();

        var error = Assert.Throws<DomainException>(() => incident.Close("Done", People.Supervisor, Now));

        Assert.Equal("Only an incident under investigation can be closed.", error.Message);
    }

    [Fact]
    public void A_closed_incident_cannot_be_closed_again()
    {
        var incident = An.Incident().UnderInvestigation().WithRootCause().Closed().Build();

        var error = Assert.Throws<DomainException>(() => incident.Close("Again", People.Supervisor, Now));

        Assert.Equal("Only an incident under investigation can be closed.", error.Message);
    }

    [Fact]
    public void Reopening_returns_the_incident_to_investigation()
    {
        var incident = An.Incident().UnderInvestigation().WithRootCause().Closed().Build();
        var later = Now.AddDays(10);

        incident.Reopen(" It happened again on the night shift ", People.Supervisor, later);

        Assert.Equal(IncidentStatus.UnderInvestigation, incident.Status);
        Assert.Null(incident.ClosedAt);
        Assert.Null(incident.ClosingSummary);
        Assert.NotNull(incident.RootCause);
        Assert.Equal(later, incident.UpdatedAt);
        var entry = incident.History[^1];
        Assert.Equal(IncidentEventKind.Reopened, entry.Kind);
        Assert.Equal("It happened again on the night shift", entry.Detail);
    }

    [Fact]
    public void A_reopened_incident_takes_new_actions()
    {
        var incident = An.Incident().UnderInvestigation().WithRootCause().Closed().Build();
        incident.Reopen("It happened again", People.Supervisor, Now);

        incident.AddCorrectiveAction("Add a speed limit sign", People.Worker, TestClock.Today, People.Supervisor, Now);

        Assert.Single(incident.Actions);
    }

    [Fact]
    public void Reopening_needs_a_reason()
    {
        var incident = An.Incident().UnderInvestigation().WithRootCause().Closed().Build();

        var error = Assert.Throws<DomainException>(() => incident.Reopen("", People.Supervisor, Now));

        Assert.Equal("Reason is required.", error.Message);
    }

    [Fact]
    public void Only_a_closed_incident_can_be_reopened()
    {
        var incident = An.Incident().UnderInvestigation().Build();

        var error = Assert.Throws<DomainException>(() => incident.Reopen("Why not", People.Supervisor, Now));

        Assert.Equal("Only a closed incident can be reopened.", error.Message);
    }
}
