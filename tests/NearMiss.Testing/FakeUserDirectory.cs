using NearMiss.Application.Users;

namespace NearMiss.Testing;

/// <summary>Knows the <see cref="SignedIn"/> users; accounts can be switched off to test that case.</summary>
public sealed class FakeUserDirectory : IUserDirectory
{
    private readonly Dictionary<string, UserSummary> _active =
        SignedIn.All.ToDictionary(u => u.Id, u => new UserSummary(u.Id, u.Name, u.Role));

    public void Deactivate(string userId) => _active.Remove(userId);

    public Task<UserSummary?> FindAsync(string userId, CancellationToken cancellationToken) =>
        Task.FromResult(_active.GetValueOrDefault(userId));

    public Task<IReadOnlyList<UserSummary>> ListActiveAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<UserSummary>>([.. _active.Values.OrderBy(u => u.Name)]);
}
