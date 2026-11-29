using NearMiss.Domain;

namespace NearMiss.Application.Incidents;

/// <summary>Loads and saves whole incidents (with their actions and history).</summary>
public interface IIncidentRepository
{
    Task<Incident?> FindAsync(int id, CancellationToken cancellationToken);

    void Add(Incident incident);

    /// <summary>Saves every change; throws <see cref="ConcurrencyConflictException"/> when someone saved first.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
