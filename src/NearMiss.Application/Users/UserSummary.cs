using NearMiss.Domain;

namespace NearMiss.Application.Users;

public sealed record UserSummary(string Id, string Name, Role Role)
{
    public bool IsManager => Role is Role.Supervisor or Role.Admin;

    public Actor AsActor() => new(Id, Name);
}
