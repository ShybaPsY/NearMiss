using NearMiss.Application.Users;
using NearMiss.Infrastructure.Persistence;

namespace NearMiss.Infrastructure.Identity;

internal sealed class UserDirectory(NearMissDbContext db) : IUserDirectory
{
    private readonly NearMissDbContext _db = db;

    public Task<UserSummary?> FindAsync(string userId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<IReadOnlyList<UserSummary>> ListActiveAsync(CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
