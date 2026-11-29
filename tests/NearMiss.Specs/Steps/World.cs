using NearMiss.Application;
using NearMiss.Application.Users;
using NearMiss.Domain;
using NearMiss.Testing;

namespace NearMiss.Specs.Steps;

/// <summary>What one scenario knows: the system under test, who is signed in, and what happened.</summary>
public sealed class World
{
    public Harness Harness { get; } = new();

    public CurrentUser User { get; set; } = SignedIn.Reporter;

    public int IncidentId { get; set; }

    public Guid ActionId { get; set; }

    public Exception? Error { get; private set; }

    public Incident Incident => Harness.Incidents.All.Single(i => i.Id == IncidentId);

    public DateOnly Today => DateOnly.FromDateTime(Harness.Time.GetUtcNow().UtcDateTime);

    /// <summary>Runs a step that is expected to be refused, keeping the reason for the "Then" steps.</summary>
    public async Task Try(Func<Task> step)
    {
        try
        {
            await step();
            Error = null;
        }
        catch (Exception e) when (e is DomainException or ForbiddenException or NotFoundException)
        {
            Error = e;
        }
    }
}
