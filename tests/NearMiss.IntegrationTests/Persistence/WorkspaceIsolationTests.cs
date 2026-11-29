using Microsoft.EntityFrameworkCore;
using NearMiss.Application.Incidents;
using NearMiss.Application.Users;
using NearMiss.Domain;
using NearMiss.Infrastructure.Identity;
using NearMiss.Infrastructure.Incidents;
using NearMiss.Infrastructure.Persistence;
using NearMiss.Infrastructure.Tenancy;
using NearMiss.IntegrationTests.Infrastructure;
using NearMiss.Testing;

namespace NearMiss.IntegrationTests.Persistence;

[Collection(PostgresCollection.Name)]
public sealed class WorkspaceIsolationTests(PostgresFixture db) : IAsyncLifetime
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private static readonly Guid Other = new("6f1d4c3a-0000-4000-8000-0000000000aa");

    public async Task InitializeAsync()
    {
        await db.ResetAsync();
        await using var context = db.CreateContext();
        context.Workspaces.Add(new Workspace
        {
            Id = Other,
            Name = "Someone's test space",
            Kind = WorkspaceKind.Private,
            CreatedAt = TestClock.Now,
            ExpiresAt = TestClock.Now.AddDays(30),
        });
        await context.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Incidents_of_one_workspace_are_invisible_from_another()
    {
        var id = await SaveAsync(An.Incident().UnderInvestigation().WithAction().Build());

        await using var other = db.CreateContext(Other);

        Assert.Null(await new IncidentRepository(other).FindAsync(id, Ct));
        Assert.Equal(0, (await new IncidentQueries(other, TimeProvider.System).SearchAsync(new IncidentSearch(), SignedIn.Admin, Ct)).TotalCount);
        Assert.Empty(await other.CorrectiveActions.ToListAsync());
        Assert.Empty(await other.IncidentEvents.ToListAsync());
    }

    [Fact]
    public async Task New_incident_data_belongs_to_the_current_workspace()
    {
        var id = await SaveAsync(An.Incident().UnderInvestigation().WithAction().Build(), Other);

        await using var check = db.CreateContext(Other);

        Assert.Equal(Other, await WorkspaceOf(check.Incidents, id));
        Assert.All(await check.CorrectiveActions.IgnoreQueryFilters().Select(a => EF.Property<Guid>(a, "WorkspaceId")).ToListAsync(),
            workspace => Assert.Equal(Other, workspace));
        Assert.All(await check.IncidentEvents.IgnoreQueryFilters().Select(e => EF.Property<Guid>(e, "WorkspaceId")).ToListAsync(),
            workspace => Assert.Equal(Other, workspace));
    }

    [Fact]
    public async Task Incident_data_is_not_saved_without_a_workspace()
    {
        await using var context = db.CreateContext(new WorkspaceScope());
        var repository = new IncidentRepository(context);
        repository.Add(An.Incident().Build());

        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.SaveChangesAsync(Ct));

        await using var check = db.CreateContext();
        Assert.Empty(await check.Incidents.IgnoreQueryFilters().ToListAsync());
    }

    [Fact]
    public async Task Without_a_workspace_nothing_is_visible()
    {
        await SaveAsync(An.Incident().Build());

        await using var context = db.CreateContext(new WorkspaceScope());

        Assert.Empty(await context.Incidents.ToListAsync());
    }

    [Fact]
    public async Task People_are_found_only_in_their_own_workspace()
    {
        await using (var context = db.CreateContext())
        {
            context.Users.AddRange(User("u-here", "Hana Here", Workspace.DefaultId), User("u-there", "Theo There", Other));
            await context.SaveChangesAsync();
        }

        await using var other = db.CreateContext(Other);
        var directory = new UserDirectory(other);

        Assert.Equal(["Theo There"], (await directory.ListActiveAsync(Ct)).Select(u => u.Name));
        Assert.Null(await directory.FindAsync("u-here", Ct));
    }

    private async Task<int> SaveAsync(Incident incident, Guid? workspace = null)
    {
        await using var context = db.CreateContext(workspace);
        var repository = new IncidentRepository(context);
        repository.Add(incident);
        await repository.SaveChangesAsync(Ct);
        return incident.Id;
    }

    private static Task<Guid> WorkspaceOf(DbSet<Incident> incidents, int id) =>
        incidents.IgnoreQueryFilters().Where(i => i.Id == id).Select(i => EF.Property<Guid>(i, "WorkspaceId")).SingleAsync();

    private static AppUser User(string id, string name, Guid workspace) => new()
    {
        Id = id,
        UserName = id + "@example.com",
        NormalizedUserName = (id + "@example.com").ToUpperInvariant(),
        Email = id + "@example.com",
        DisplayName = name,
        Role = Role.Reporter,
        WorkspaceId = workspace,
    };
}
