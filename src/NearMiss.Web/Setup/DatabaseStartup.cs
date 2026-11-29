using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NearMiss.Infrastructure.Persistence;

namespace NearMiss.Web.Setup;

public static class DatabaseStartup
{
    /// <summary>Applies migrations and creates first accounts and demo data, as configured.</summary>
    public static async Task PrepareDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;

        if (services.GetRequiredService<IOptions<DatabaseOptions>>().Value.MigrateOnStartup)
        {
            await services.GetRequiredService<NearMissDbContext>().Database.MigrateAsync();
        }

        await services.GetRequiredService<AccountSeeder>().SeedInitialAdminAsync();
        if (services.GetRequiredService<IOptions<DemoOptions>>().Value.Enabled)
        {
            var seeder = services.GetRequiredService<DemoSeeder>();
            await seeder.ResetSampleAsync(CancellationToken.None);
            await seeder.DeleteExpiredSpacesAsync(services.GetRequiredService<TimeProvider>().GetUtcNow(), CancellationToken.None);
        }
    }
}
