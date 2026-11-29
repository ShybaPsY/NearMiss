using NearMiss.Application.Users;
using NearMiss.Infrastructure.Identity;
using NearMiss.Infrastructure.Tenancy;
using NearMiss.IntegrationTests.Infrastructure;

namespace NearMiss.IntegrationTests.Persistence;

[Collection(PostgresCollection.Name)]
public sealed class UserDirectoryTests(PostgresFixture db) : IAsyncLifetime
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    public async Task InitializeAsync()
    {
        await db.ResetAsync();
        await using var context = db.CreateContext();
        context.Users.AddRange(
            User("u-sam", "Sam Supervisor", Role.Supervisor),
            User("u-ada", "Ada Admin", Role.Admin),
            User("u-walter", "Walter Worker", Role.Reporter),
            User("u-old", "Olga Former", Role.Supervisor, active: false));
        await context.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task An_active_user_is_found_with_their_role()
    {
        await using var context = db.CreateContext();

        var user = await new UserDirectory(context).FindAsync("u-sam", Ct);

        Assert.Equal(new UserSummary("u-sam", "Sam Supervisor", Role.Supervisor), user);
    }

    [Theory]
    [InlineData("u-old")]
    [InlineData("u-nobody")]
    public async Task Inactive_or_unknown_users_are_not_found(string id)
    {
        await using var context = db.CreateContext();

        Assert.Null(await new UserDirectory(context).FindAsync(id, Ct));
    }

    [Fact]
    public async Task Active_users_are_listed_by_name()
    {
        await using var context = db.CreateContext();

        var users = await new UserDirectory(context).ListActiveAsync(Ct);

        Assert.Equal(["Ada Admin", "Sam Supervisor", "Walter Worker"], users.Select(u => u.Name));
    }

    private static AppUser User(string id, string name, Role role, bool active = true) => new()
    {
        Id = id,
        UserName = id + "@example.com",
        NormalizedUserName = (id + "@example.com").ToUpperInvariant(),
        Email = id + "@example.com",
        DisplayName = name,
        Role = role,
        IsActive = active,
        WorkspaceId = Workspace.DefaultId,
    };
}
