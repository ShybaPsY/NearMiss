using NearMiss.Application.Incidents;
using NearMiss.Application.Users;
using NearMiss.Infrastructure.Persistence;

namespace NearMiss.Infrastructure.Incidents;

internal sealed class IncidentQueries(NearMissDbContext db, TimeProvider time) : IIncidentQueries
{
    private readonly NearMissDbContext _db = db;
    private readonly TimeProvider _time = time;

    public Task<PagedList<IncidentListItem>> SearchAsync(
        IncidentSearch search, CurrentUser user, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<IReadOnlyList<IncidentListItem>> ExportAsync(
        IncidentSearch search, CurrentUser user, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<IReadOnlyList<AssignedAction>> OpenActionsAssignedToAsync(
        string userId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Dashboard> DashboardAsync(CurrentUser user, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
