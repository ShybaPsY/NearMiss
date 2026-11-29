using NearMiss.Domain;

namespace NearMiss.Application.Users;

public sealed record UserSummary(string Id, string Name, Role Role)
{
    public bool IsManager => throw new NotImplementedException();

    public Actor AsActor() => throw new NotImplementedException();
}
