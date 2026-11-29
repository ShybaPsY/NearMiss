namespace NearMiss.Application.Users;

/// <summary>Looks up the people who can take part in incidents (active accounts only).</summary>
public interface IUserDirectory
{
    Task<UserSummary?> FindAsync(string userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<UserSummary>> ListActiveAsync(CancellationToken cancellationToken);
}
