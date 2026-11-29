using NearMiss.Domain;

namespace NearMiss.Application.Users;

/// <summary>The signed-in person on whose behalf a service runs.</summary>
public sealed record CurrentUser(string Id, string Name, Role Role)
{
    /// <summary>Supervisors and admins run investigations; reporters only report and do their actions.</summary>
    public bool IsManager => Role is Role.Supervisor or Role.Admin;

    public Actor AsActor() => new(Id, Name);
}
