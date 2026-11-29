using Microsoft.Extensions.Options;

namespace NearMiss.Web.Setup;

/// <summary>
/// While the demo runs: puts the sample space back to its sample data and deletes expired
/// test spaces, every <see cref="DemoOptions.ResetEvery"/>. The same happens at every start.
/// </summary>
public sealed class DemoMaintenance(
    IServiceScopeFactory scopes,
    TimeProvider time,
    IOptions<DemoOptions> options,
    ILogger<DemoMaintenance> logger) : BackgroundService
{
    private readonly IServiceScopeFactory _scopes = scopes;
    private readonly TimeProvider _time = time;
    private readonly DemoOptions _options = options.Value;
    private readonly ILogger<DemoMaintenance> _logger = logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_options.ResetEvery, _time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = _scopes.CreateAsyncScope();
                var seeder = scope.ServiceProvider.GetRequiredService<DemoSeeder>();
                await seeder.ResetSampleAsync(stoppingToken);
                var deleted = await seeder.DeleteExpiredSpacesAsync(_time.GetUtcNow(), stoppingToken);
                _logger.LogInformation("Demo maintenance done; {Deleted} expired test spaces deleted", deleted);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                // A failed round must not stop the next ones.
                _logger.LogError(e, "Demo maintenance failed; it runs again at the next interval");
            }
        }
    }
}
