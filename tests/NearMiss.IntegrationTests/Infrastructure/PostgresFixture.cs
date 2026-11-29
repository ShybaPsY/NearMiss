using Microsoft.EntityFrameworkCore;
using NearMiss.Infrastructure.Persistence;
using NearMiss.Infrastructure.Tenancy;
using Testcontainers.PostgreSql;

namespace NearMiss.IntegrationTests.Infrastructure;

/// <summary>
/// One real PostgreSQL (in Docker) for the whole test run, with the migrations applied.
/// Tests call <see cref="ResetAsync"/> first, so each one starts from empty tables.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18-alpine").Build();

    public string ConnectionString => _container.GetConnectionString();

    /// <summary>A context working in the given workspace (by default the one a real installation has).</summary>
    public NearMissDbContext CreateContext(Guid? workspace = null) =>
        CreateContext(WorkspaceScope.Of(workspace ?? Workspace.DefaultId));

    public NearMissDbContext CreateContext(WorkspaceScope scope) =>
        new(new DbContextOptionsBuilder<NearMissDbContext>().UseNpgsql(ConnectionString).Options, scope);

    /// <summary>Empties every table except the default workspace the migrations create.</summary>
    public async Task ResetAsync()
    {
        await using var db = CreateContext();
        await db.Database.ExecuteSqlRawAsync(
            """
            TRUNCATE "IncidentEvents", "CorrectiveActions", "Incidents", "AspNetUserClaims",
                     "AspNetUserLogins", "AspNetUserTokens", "AspNetUsers" RESTART IDENTITY CASCADE;
            DELETE FROM "Workspaces" WHERE "Id" <> '6f1d4c3a-0000-4000-8000-000000000001';
            """);
    }

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();
}

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "PostgreSQL";
}
