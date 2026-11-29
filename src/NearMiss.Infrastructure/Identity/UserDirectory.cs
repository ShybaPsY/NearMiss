using Microsoft.EntityFrameworkCore;
using NearMiss.Application.Users;
using NearMiss.Infrastructure.Persistence;

namespace NearMiss.Infrastructure.Identity;

internal sealed class UserDirectory(NearMissDbContext db) : IUserDirectory
{
    private readonly NearMissDbContext _db = db;

    public Task<UserSummary?> FindAsync(string userId, CancellationToken cancellationToken) =>
        Active()
            .Where(u => u.Id == userId)
            .Select(u => new UserSummary(u.Id, u.DisplayName, u.Role))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<UserSummary>> ListActiveAsync(CancellationToken cancellationToken) =>
        await Active()
            .OrderBy(u => u.DisplayName)
            .Select(u => new UserSummary(u.Id, u.DisplayName, u.Role))
            .ToListAsync(cancellationToken);

    private IQueryable<AppUser> Active() =>
        _db.Users.AsNoTracking().Where(u => u.IsActive && u.WorkspaceId == _db.WorkspaceFilter);
}
