using Microsoft.EntityFrameworkCore;
using NearMiss.Application;
using NearMiss.Application.Incidents;
using NearMiss.Domain;
using NearMiss.Infrastructure.Persistence;
using Npgsql;

namespace NearMiss.Infrastructure.Incidents;

internal sealed class IncidentRepository(NearMissDbContext db) : IIncidentRepository
{
    private readonly NearMissDbContext _db = db;

    public Task<Incident?> FindAsync(int id, CancellationToken cancellationToken) =>
        _db.Incidents
            .Include(i => i.Actions)
            .Include(i => i.History)
            .AsSplitQuery()
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public void Add(Incident incident) => _db.Incidents.Add(incident);

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException e)
        {
            throw new ConcurrencyConflictException(e);
        }
        catch (DbUpdateException e) when (IsNumberingClash(e))
        {
            // Two saves of the same incident numbered their new history entry (or action) alike;
            // the unique index stopped the second one before the row-version check was reached.
            throw new ConcurrencyConflictException(e);
        }
    }

    private static bool IsNumberingClash(DbUpdateException e) =>
        e.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "IX_IncidentEvents_IncidentId_Sequence" or "IX_CorrectiveActions_IncidentId_Number",
        };
}
