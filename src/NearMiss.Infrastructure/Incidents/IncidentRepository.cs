using NearMiss.Application.Incidents;
using NearMiss.Domain;
using NearMiss.Infrastructure.Persistence;

namespace NearMiss.Infrastructure.Incidents;

internal sealed class IncidentRepository(NearMissDbContext db) : IIncidentRepository
{
    private readonly NearMissDbContext _db = db;

    public Task<Incident?> FindAsync(int id, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public void Add(Incident incident) => throw new NotImplementedException();

    public Task SaveChangesAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
}
