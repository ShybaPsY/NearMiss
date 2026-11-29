using NearMiss.Application.Users;
using NearMiss.Testing;

namespace NearMiss.IntegrationTests.Web;

public sealed record TestUser(string Id, string Email, string Name, Role Role);

/// <summary>Accounts created before every web test; the ids match <see cref="People"/>.</summary>
public static class TestUsers
{
    public const string Password = "Correct-Horse-9";

    public static readonly TestUser Rita = new(People.Reporter.Id, "rita@nearmiss.test", People.Reporter.Name, Role.Reporter);
    public static readonly TestUser Walter = new(People.Worker.Id, "walter@nearmiss.test", People.Worker.Name, Role.Reporter);
    public static readonly TestUser Sam = new(People.Supervisor.Id, "sam@nearmiss.test", People.Supervisor.Name, Role.Supervisor);
    public static readonly TestUser Sofia =
        new(People.OtherSupervisor.Id, "sofia@nearmiss.test", People.OtherSupervisor.Name, Role.Supervisor);
    public static readonly TestUser Ada = new(People.Admin.Id, "ada@nearmiss.test", People.Admin.Name, Role.Admin);

    public static IReadOnlyList<TestUser> All { get; } = [Rita, Walter, Sam, Sofia, Ada];
}
