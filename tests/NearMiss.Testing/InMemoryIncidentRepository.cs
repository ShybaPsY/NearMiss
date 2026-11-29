using NearMiss.Application.Incidents;
using NearMiss.Domain;

namespace NearMiss.Testing;

/// <summary>Keeps incidents in a dictionary and numbers them like the database would.</summary>
public sealed class InMemoryIncidentRepository : IIncidentRepository
{
    private readonly Dictionary<int, Incident> _incidents = [];
    private readonly List<Incident> _pending = [];
    private int _nextId = 1;

    public int SaveCount { get; private set; }

    public IReadOnlyCollection<Incident> All => _incidents.Values;

    /// <summary>Puts an incident straight into the store, as if saved earlier, and returns its id.</summary>
    public int Store(Incident incident)
    {
        Add(incident);
        AssignIds();
        return incident.Id;
    }

    public Task<Incident?> FindAsync(int id, CancellationToken cancellationToken) =>
        Task.FromResult(_incidents.GetValueOrDefault(id));

    public void Add(Incident incident) => _pending.Add(incident);

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        AssignIds();
        SaveCount++;
        return Task.CompletedTask;
    }

    private void AssignIds()
    {
        foreach (var incident in _pending)
        {
            // Id has a private setter, which the database normally fills in.
            typeof(Incident).GetProperty(nameof(Incident.Id))!.SetValue(incident, _nextId++);
            _incidents.Add(incident.Id, incident);
        }

        _pending.Clear();
    }
}
