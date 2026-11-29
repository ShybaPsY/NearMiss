using NearMiss.Domain;
using NearMiss.Testing;

namespace NearMiss.Application.Tests;

public class ReportingServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly Harness _h = new();

    [Fact]
    public async Task Reporting_saves_the_incident_and_returns_its_id()
    {
        var id = await _h.Service.ReportAsync(An.Incident().Report, SignedIn.Reporter, Ct);

        var saved = Assert.Single(_h.Incidents.All);
        Assert.Equal(id, saved.Id);
        Assert.Equal(SignedIn.Reporter.Id, saved.ReportedById);
        Assert.Equal(SignedIn.Reporter.Name, saved.ReportedByName);
        Assert.Equal(1, _h.Incidents.SaveCount);
    }

    [Fact]
    public async Task Reporting_uses_the_current_time()
    {
        _h.Time.Advance(TimeSpan.FromHours(5));

        await _h.Service.ReportAsync(An.Incident().Report, SignedIn.Reporter, Ct);

        Assert.Equal(TestClock.Now.AddHours(5), Assert.Single(_h.Incidents.All).ReportedAt);
    }

    [Theory]
    [MemberData(nameof(EveryRole))]
    public async Task Anyone_can_report(string userId)
    {
        var user = SignedIn.All.Single(u => u.Id == userId);

        await _h.Service.ReportAsync(An.Incident().Report, user, Ct);

        Assert.Single(_h.Incidents.All);
    }

    [Fact]
    public async Task A_rejected_report_is_not_saved()
    {
        var report = An.Incident().Report with { Title = "" };

        await Assert.ThrowsAsync<DomainException>(() => _h.Service.ReportAsync(report, SignedIn.Reporter, Ct));

        Assert.Empty(_h.Incidents.All);
        Assert.Equal(0, _h.Incidents.SaveCount);
    }

    public static TheoryData<string> EveryRole() => [.. SignedIn.All.Select(u => u.Id)];
}
