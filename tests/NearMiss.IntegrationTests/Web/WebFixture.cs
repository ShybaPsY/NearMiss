using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using NearMiss.Domain;
using NearMiss.Infrastructure.Identity;
using NearMiss.Infrastructure.Incidents;
using NearMiss.Infrastructure.Tenancy;
using NearMiss.IntegrationTests.Infrastructure;
using NearMiss.Testing;

namespace NearMiss.IntegrationTests.Web;

/// <summary>
/// The real web app (all middleware, MVC, Identity, EF Core) on its own PostgreSQL container,
/// with the clock fixed at <see cref="TestClock.Now"/>.
/// </summary>
public sealed class WebFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    private static readonly string PasswordHash = new PasswordHasher<AppUser>().HashPassword(new AppUser(), TestUsers.Password);

    public PostgresFixture Database { get; } = new();

    public FakeTimeProvider Time { get; } = new(TestClock.Now);

    /// <summary>A fresh browser session (its own cookies) that does not follow redirects by itself.</summary>
    public Browser NewBrowser() => new(CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }));

    /// <summary>Empties the database and creates the <see cref="TestUsers"/>.</summary>
    public async Task ResetAsync()
    {
        await Database.ResetAsync();
        await using var db = Database.CreateContext();
        foreach (var user in TestUsers.All)
        {
            db.Users.Add(new AppUser
            {
                Id = user.Id,
                UserName = user.Email,
                NormalizedUserName = user.Email.ToUpperInvariant(),
                Email = user.Email,
                NormalizedEmail = user.Email.ToUpperInvariant(),
                EmailConfirmed = true,
                DisplayName = user.Name,
                Role = user.Role,
                PasswordHash = PasswordHash,
                SecurityStamp = Guid.NewGuid().ToString(),
                LockoutEnabled = true,
                WorkspaceId = Workspace.DefaultId,
            });
        }

        await db.SaveChangesAsync();
    }

    /// <summary>Saves incidents built with the test builders, straight through the repository.</summary>
    public async Task<int> SeedAsync(Incident incident)
    {
        await using var db = Database.CreateContext();
        var repository = new IncidentRepository(db);
        repository.Add(incident);
        await repository.SaveChangesAsync(CancellationToken.None);
        return incident.Id;
    }

    public async Task InitializeAsync() => await Database.InitializeAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await Database.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:NearMiss", Database.ConnectionString);
        builder.UseSetting("Database:MigrateOnStartup", "false");
        builder.UseSetting("Demo:Enabled", "false");
        builder.UseSetting("Site:TimeZone", "UTC");
        // All test requests come from the same address; the limit itself has its own test.
        builder.UseSetting("RateLimiting:SignInPerMinute", "10000");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Time);
        });
    }
}

[CollectionDefinition(Name)]
public sealed class WebCollection : ICollectionFixture<WebFixture>
{
    public const string Name = "Web";
}
