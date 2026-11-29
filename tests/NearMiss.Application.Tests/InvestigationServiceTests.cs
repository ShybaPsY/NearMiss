using NearMiss.Domain;
using NearMiss.Testing;

namespace NearMiss.Application.Tests;

public class InvestigationServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly Harness _h = new();

    [Fact]
    public async Task A_supervisor_starts_the_investigation_with_another_supervisor()
    {
        var id = _h.Incidents.Store(An.Incident().Build());

        await _h.Service.StartInvestigationAsync(id, People.OtherSupervisor.Id, SignedIn.Supervisor, Ct);

        var incident = _h.Incidents.All.Single();
        Assert.Equal(IncidentStatus.UnderInvestigation, incident.Status);
        Assert.Equal(People.OtherSupervisor.Name, incident.InvestigatorName);
        Assert.Equal(People.Supervisor.Name, incident.History[^1].ActorName);
        Assert.Equal(1, _h.Incidents.SaveCount);
    }

    [Fact]
    public async Task An_admin_can_investigate()
    {
        var id = _h.Incidents.Store(An.Incident().Build());

        await _h.Service.StartInvestigationAsync(id, People.Admin.Id, SignedIn.Admin, Ct);

        Assert.Equal(People.Admin.Name, _h.Incidents.All.Single().InvestigatorName);
    }

    [Fact]
    public async Task A_reporter_cannot_start_an_investigation()
    {
        var id = _h.Incidents.Store(An.Incident().Build());

        await Assert.ThrowsAsync<ForbiddenException>(
            () => _h.Service.StartInvestigationAsync(id, People.Supervisor.Id, SignedIn.Reporter, Ct));

        Assert.Equal(0, _h.Incidents.SaveCount);
    }

    [Fact]
    public async Task The_investigator_must_be_a_manager()
    {
        var id = _h.Incidents.Store(An.Incident().Build());

        var error = await Assert.ThrowsAsync<DomainException>(
            () => _h.Service.StartInvestigationAsync(id, People.Worker.Id, SignedIn.Supervisor, Ct));

        Assert.Equal("The investigator must be a supervisor or an admin.", error.Message);
        Assert.Equal(0, _h.Incidents.SaveCount);
    }

    [Fact]
    public async Task The_investigator_must_have_an_active_account()
    {
        var id = _h.Incidents.Store(An.Incident().Build());
        _h.Users.Deactivate(People.OtherSupervisor.Id);

        var error = await Assert.ThrowsAsync<DomainException>(
            () => _h.Service.StartInvestigationAsync(id, People.OtherSupervisor.Id, SignedIn.Supervisor, Ct));

        Assert.Equal("Investigator not found.", error.Message);
    }

    [Fact]
    public async Task An_unknown_incident_is_not_found()
    {
        var error = await Assert.ThrowsAsync<NotFoundException>(
            () => _h.Service.StartInvestigationAsync(42, People.Supervisor.Id, SignedIn.Supervisor, Ct));

        Assert.Equal("Incident 42 not found.", error.Message);
    }

    [Fact]
    public async Task A_supervisor_records_the_root_cause()
    {
        var id = _h.Incidents.Store(An.Incident().UnderInvestigation().Build());
        _h.Time.Advance(TimeSpan.FromHours(1));

        await _h.Service.RecordRootCauseAsync(id, "Blind corner", SignedIn.Supervisor, Ct);

        var incident = _h.Incidents.All.Single();
        Assert.Equal("Blind corner", incident.RootCause);
        Assert.Equal(TestClock.Now.AddHours(1), incident.UpdatedAt);
        Assert.Equal(1, _h.Incidents.SaveCount);
    }

    [Fact]
    public async Task A_reporter_cannot_record_the_root_cause()
    {
        var id = _h.Incidents.Store(An.Incident().UnderInvestigation().Build());

        await Assert.ThrowsAsync<ForbiddenException>(
            () => _h.Service.RecordRootCauseAsync(id, "Blind corner", SignedIn.Reporter, Ct));
    }
}
