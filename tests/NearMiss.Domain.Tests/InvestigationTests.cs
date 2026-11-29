using NearMiss.Domain;
using NearMiss.Testing;

namespace NearMiss.Domain.Tests;

public class InvestigationTests
{
    private static readonly DateTimeOffset Now = TestClock.Now;

    [Fact]
    public void Starting_an_investigation_assigns_the_investigator()
    {
        var incident = An.Incident().Build();
        var later = Now.AddHours(1);

        incident.StartInvestigation(People.OtherSupervisor, People.Supervisor, later);

        Assert.Equal(IncidentStatus.UnderInvestigation, incident.Status);
        Assert.Equal(People.OtherSupervisor.Id, incident.InvestigatorId);
        Assert.Equal(People.OtherSupervisor.Name, incident.InvestigatorName);
        Assert.Equal(later, incident.UpdatedAt);
    }

    [Fact]
    public void Starting_an_investigation_is_recorded_with_the_investigator_name()
    {
        var incident = An.Incident().Build();

        incident.StartInvestigation(People.OtherSupervisor, People.Supervisor, Now);

        var entry = incident.History[^1];
        Assert.Equal(IncidentEventKind.InvestigationStarted, entry.Kind);
        Assert.Equal(People.Supervisor.Id, entry.ActorId);
        Assert.Equal(People.OtherSupervisor.Name, entry.Detail);
    }

    [Fact]
    public void An_investigation_can_only_start_once()
    {
        var incident = An.Incident().UnderInvestigation().Build();

        var error = Assert.Throws<DomainException>(
            () => incident.StartInvestigation(People.Supervisor, People.Supervisor, Now));

        Assert.Equal("Only a newly reported incident can be put under investigation.", error.Message);
    }

    [Fact]
    public void The_root_cause_is_recorded_during_the_investigation()
    {
        var incident = An.Incident().UnderInvestigation().Build();

        incident.RecordRootCause("  Missing convex mirror at the aisle end ", People.Supervisor, Now);

        Assert.Equal("Missing convex mirror at the aisle end", incident.RootCause);
        var entry = incident.History[^1];
        Assert.Equal(IncidentEventKind.RootCauseRecorded, entry.Kind);
        Assert.Equal("Missing convex mirror at the aisle end", entry.Detail);
    }

    [Fact]
    public void The_root_cause_can_be_revised()
    {
        var incident = An.Incident().UnderInvestigation().WithRootCause("First guess").Build();

        incident.RecordRootCause("Second, better analysis", People.Supervisor, Now);

        Assert.Equal("Second, better analysis", incident.RootCause);
        Assert.Equal(2, incident.History.Count(e => e.Kind == IncidentEventKind.RootCauseRecorded));
    }

    [Fact]
    public void The_root_cause_needs_an_investigation_in_progress()
    {
        var incident = An.Incident().Build();

        var error = Assert.Throws<DomainException>(
            () => incident.RecordRootCause("Anything", People.Supervisor, Now));

        Assert.Equal("The root cause can only be recorded while the incident is under investigation.", error.Message);
    }

    [Fact]
    public void The_root_cause_cannot_be_empty()
    {
        var incident = An.Incident().UnderInvestigation().Build();

        var error = Assert.Throws<DomainException>(() => incident.RecordRootCause(" ", People.Supervisor, Now));

        Assert.Equal("Root cause is required.", error.Message);
    }

    [Fact]
    public void The_root_cause_has_a_maximum_length()
    {
        var incident = An.Incident().UnderInvestigation().Build();

        var error = Assert.Throws<DomainException>(
            () => incident.RecordRootCause(new string('x', Limits.RootCause + 1), People.Supervisor, Now));

        Assert.Equal($"Root cause must be at most {Limits.RootCause} characters.", error.Message);
    }

    [Fact]
    public void An_investigation_is_not_overdue_until_the_deadline_passes()
    {
        var incident = An.Incident().WithSeverity(Severity.Critical).Build();

        Assert.False(incident.IsInvestigationOverdue(Now.AddHours(23)));
        Assert.False(incident.IsInvestigationOverdue(incident.InvestigationDueAt));
        Assert.True(incident.IsInvestigationOverdue(incident.InvestigationDueAt.AddSeconds(1)));
    }

    [Fact]
    public void Recording_the_root_cause_ends_the_overdue_state()
    {
        var incident = An.Incident().WithSeverity(Severity.Critical).UnderInvestigation().WithRootCause().Build();

        Assert.False(incident.IsInvestigationOverdue(Now.AddDays(30)));
    }

    [Fact]
    public void History_entries_are_numbered_in_the_order_they_happened()
    {
        var incident = An.Incident().UnderInvestigation().WithRootCause().Build();

        Assert.Equal([1, 2, 3], incident.History.Select(e => e.Sequence));
    }
}
