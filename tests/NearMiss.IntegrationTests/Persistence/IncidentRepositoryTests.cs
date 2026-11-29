using NearMiss.Application;
using NearMiss.Domain;
using NearMiss.Infrastructure.Incidents;
using NearMiss.IntegrationTests.Infrastructure;
using NearMiss.Testing;

namespace NearMiss.IntegrationTests.Persistence;

[Collection(PostgresCollection.Name)]
public sealed class IncidentRepositoryTests(PostgresFixture db) : IAsyncLifetime
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    public Task InitializeAsync() => db.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task A_whole_incident_is_saved_and_loaded_back()
    {
        var original = An.Incident().WithSeverity(Severity.High).WithType(IncidentType.Injury).UnderInvestigation()
            .WithRootCause("Blind corner").WithAction(ActionStatus.Completed).WithAction(ActionStatus.Cancelled)
            .Closed("All done").Build();
        await SaveNewAsync(original);

        await using var context = db.CreateContext();
        var loaded = await new IncidentRepository(context).FindAsync(original.Id, Ct);

        Assert.NotNull(loaded);
        Assert.Equal(original.Title, loaded.Title);
        Assert.Equal(original.Description, loaded.Description);
        Assert.Equal(IncidentType.Injury, loaded.Type);
        Assert.Equal(Severity.High, loaded.Severity);
        Assert.Equal(original.Location, loaded.Location);
        Assert.Equal(original.OccurredAt, loaded.OccurredAt);
        Assert.Equal(original.ReportedAt, loaded.ReportedAt);
        Assert.Equal(original.ReportedByName, loaded.ReportedByName);
        Assert.Equal(IncidentStatus.Closed, loaded.Status);
        Assert.Equal(original.InvestigationDueAt, loaded.InvestigationDueAt);
        Assert.Equal(original.InvestigatorName, loaded.InvestigatorName);
        Assert.Equal("Blind corner", loaded.RootCause);
        Assert.Equal(original.ClosedAt, loaded.ClosedAt);
        Assert.Equal("All done", loaded.ClosingSummary);

        Assert.Equal(
            original.Actions.Select(a => (a.Id, a.Number, a.Description, a.AssigneeName, a.DueDate, a.Status)),
            loaded.Actions.OrderBy(a => a.Number).Select(a => (a.Id, a.Number, a.Description, a.AssigneeName, a.DueDate, a.Status)));
        Assert.Equal(
            original.History.Select(e => (e.Id, e.Sequence, e.Kind, e.ActorName, e.At, e.Detail)),
            loaded.History.OrderBy(e => e.Sequence).Select(e => (e.Id, e.Sequence, e.Kind, e.ActorName, e.At, e.Detail)));
    }

    [Fact]
    public async Task An_unknown_incident_is_null()
    {
        await using var context = db.CreateContext();

        Assert.Null(await new IncidentRepository(context).FindAsync(404, Ct));
    }

    [Fact]
    public async Task Ids_are_given_by_the_database()
    {
        var first = An.Incident().Build();
        var second = An.Incident().Build();

        await SaveNewAsync(first);
        await SaveNewAsync(second);

        Assert.Equal(1, first.Id);
        Assert.Equal(2, second.Id);
    }

    [Fact]
    public async Task Changes_to_a_loaded_incident_are_saved_including_new_actions()
    {
        var incident = An.Incident().UnderInvestigation().Build();
        await SaveNewAsync(incident);

        await using (var context = db.CreateContext())
        {
            var repository = new IncidentRepository(context);
            var loaded = (await repository.FindAsync(incident.Id, Ct))!;
            loaded.RecordRootCause("Blind corner", People.Supervisor, TestClock.Now);
            var action = loaded.AddCorrectiveAction("Install a mirror", People.Worker, TestClock.Today, People.Supervisor, TestClock.Now);
            loaded.CompleteAction(action.Id, "Installed", People.Worker, TestClock.Now);
            await repository.SaveChangesAsync(Ct);
        }

        await using var check = db.CreateContext();
        var reloaded = (await new IncidentRepository(check).FindAsync(incident.Id, Ct))!;
        Assert.Equal("Blind corner", reloaded.RootCause);
        Assert.Equal(ActionStatus.Completed, Assert.Single(reloaded.Actions).Status);
        Assert.Equal(5, reloaded.History.Count);
    }

    [Fact]
    public async Task Two_people_saving_the_same_incident_at_once_cannot_overwrite_each_other()
    {
        var incident = An.Incident().UnderInvestigation().Build();
        await SaveNewAsync(incident);

        await using var first = db.CreateContext();
        await using var second = db.CreateContext();
        var firstCopy = (await new IncidentRepository(first).FindAsync(incident.Id, Ct))!;
        var secondCopy = (await new IncidentRepository(second).FindAsync(incident.Id, Ct))!;

        firstCopy.RecordRootCause("First analysis", People.Supervisor, TestClock.Now);
        await new IncidentRepository(first).SaveChangesAsync(Ct);
        secondCopy.RecordRootCause("Second analysis", People.OtherSupervisor, TestClock.Now);

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => new IncidentRepository(second).SaveChangesAsync(Ct));
        await using var check = db.CreateContext();
        Assert.Equal("First analysis", (await new IncidentRepository(check).FindAsync(incident.Id, Ct))!.RootCause);
    }

    private async Task SaveNewAsync(Incident incident)
    {
        await using var context = db.CreateContext();
        var repository = new IncidentRepository(context);
        repository.Add(incident);
        await repository.SaveChangesAsync(Ct);
    }
}
