using Microsoft.EntityFrameworkCore;
using NearMiss.Infrastructure.Persistence;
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

    public NearMissDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<NearMissDbContext>().UseNpgsql(ConnectionString).Options);

    public async Task ResetAsync()
    {
        await using var db = CreateContext();
        await db.Database.ExecuteSqlRawAsync(
            """
            TRUNCATE "IncidentEvents", "CorrectiveActions", "Incidents", "AspNetUserClaims",
                     "AspNetUserLogins", "AspNetUserTokens", "AspNetUsers" RESTART IDENTITY CASCADE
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
