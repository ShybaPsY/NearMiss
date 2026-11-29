using Microsoft.Extensions.Time.Testing;
using NearMiss.Application.Incidents;

namespace NearMiss.Testing;

/// <summary>An <see cref="IncidentService"/> wired to in-memory fakes and a controllable clock.</summary>
public sealed class Harness
{
    public InMemoryIncidentRepository Incidents { get; } = new();

    public FakeUserDirectory Users { get; } = new();

    public FakeTimeProvider Time { get; } = new(TestClock.Now);

    public IncidentService Service => new(Incidents, Users, Time);
}
