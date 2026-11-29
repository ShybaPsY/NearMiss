using NearMiss.Application.Users;

namespace NearMiss.Testing;

/// <summary>The <see cref="People"/> as signed-in users, with their roles.</summary>
public static class SignedIn
{
    public static readonly CurrentUser Reporter = new(People.Reporter.Id, People.Reporter.Name, Role.Reporter);
    public static readonly CurrentUser Worker = new(People.Worker.Id, People.Worker.Name, Role.Reporter);
    public static readonly CurrentUser Supervisor = new(People.Supervisor.Id, People.Supervisor.Name, Role.Supervisor);
    public static readonly CurrentUser OtherSupervisor =
        new(People.OtherSupervisor.Id, People.OtherSupervisor.Name, Role.Supervisor);
    public static readonly CurrentUser Admin = new(People.Admin.Id, People.Admin.Name, Role.Admin);

    public static IReadOnlyList<CurrentUser> All { get; } = [Reporter, Worker, Supervisor, OtherSupervisor, Admin];
}
