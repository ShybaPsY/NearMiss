using NearMiss.Domain;
using NearMiss.Testing;

namespace NearMiss.Application.Tests;

public class ClosingServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly Harness _h = new();

    [Fact]
    public async Task A_supervisor_closes_a_finished_investigation()
    {
        var id = _h.Incidents.Store(An.Incident().UnderInvestigation().WithRootCause().Build());

        await _h.Service.CloseAsync(id, "Mirror installed", SignedIn.Supervisor, Ct);

        Assert.Equal(IncidentStatus.Closed, _h.Incidents.All.Single().Status);
        Assert.Equal(1, _h.Incidents.SaveCount);
    }

    [Fact]
    public async Task A_broken_closing_rule_is_reported_and_nothing_is_saved()
    {
        var id = _h.Incidents.Store(An.Incident().UnderInvestigation().WithRootCause().WithAction().Build());

        var error = await Assert.ThrowsAsync<DomainException>(
            () => _h.Service.CloseAsync(id, "Mirror installed", SignedIn.Supervisor, Ct));

        Assert.Equal("1 corrective action is still open.", error.Message);
        Assert.Equal(0, _h.Incidents.SaveCount);
    }

    [Fact]
    public async Task A_reporter_cannot_close()
    {
        var id = _h.Incidents.Store(An.Incident().UnderInvestigation().WithRootCause().Build());

        await Assert.ThrowsAsync<ForbiddenException>(
            () => _h.Service.CloseAsync(id, "Mirror installed", SignedIn.Reporter, Ct));
    }

    [Fact]
    public async Task A_supervisor_reopens_a_closed_incident()
    {
        var id = _h.Incidents.Store(An.Incident().UnderInvestigation().WithRootCause().Closed().Build());

        await _h.Service.ReopenAsync(id, "Happened again", SignedIn.Supervisor, Ct);

        Assert.Equal(IncidentStatus.UnderInvestigation, _h.Incidents.All.Single().Status);
        Assert.Equal(1, _h.Incidents.SaveCount);
    }

    [Fact]
    public async Task A_reporter_cannot_reopen()
    {
        var id = _h.Incidents.Store(An.Incident().UnderInvestigation().WithRootCause().Closed().Build());

        await Assert.ThrowsAsync<ForbiddenException>(
            () => _h.Service.ReopenAsync(id, "Happened again", SignedIn.Reporter, Ct));
    }
}
