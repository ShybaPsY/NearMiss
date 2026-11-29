using NearMiss.Application.Incidents;
using NearMiss.Application.Users;
using NearMiss.Testing;

namespace NearMiss.Application.Tests;

public class PermissionsTests
{
    [Theory]
    [InlineData(Role.Reporter, false)]
    [InlineData(Role.Supervisor, true)]
    [InlineData(Role.Admin, true)]
    public void Supervisors_and_admins_are_managers(Role role, bool manager)
    {
        var user = new CurrentUser("id", "Name", role);
        var summary = new UserSummary("id", "Name", role);

        Assert.Equal(manager, user.IsManager);
        Assert.Equal(manager, summary.IsManager);
        Assert.Equal(manager, Permissions.CanManage(user));
    }

    [Fact]
    public void Users_act_under_their_own_name()
    {
        Assert.Equal(People.Supervisor, SignedIn.Supervisor.AsActor());
        Assert.Equal(People.Worker, new UserSummary(People.Worker.Id, People.Worker.Name, Role.Reporter).AsActor());
    }

    [Fact]
    public void Managers_see_every_incident()
    {
        var incident = An.Incident().ReportedBy(People.Reporter).Build();

        Assert.True(Permissions.CanView(SignedIn.Supervisor, incident));
        Assert.True(Permissions.CanView(SignedIn.Admin, incident));
    }

    [Fact]
    public void Reporters_see_what_they_reported()
    {
        var incident = An.Incident().ReportedBy(People.Reporter).Build();

        Assert.True(Permissions.CanView(SignedIn.Reporter, incident));
        Assert.False(Permissions.CanView(SignedIn.Worker, incident));
    }

    [Fact]
    public void Reporters_see_incidents_where_they_have_an_action()
    {
        var incident = An.Incident().ReportedBy(People.Reporter).UnderInvestigation()
            .WithAction(assignee: People.Worker).Build();

        Assert.True(Permissions.CanView(SignedIn.Worker, incident));
    }

    [Fact]
    public void Only_the_assignee_or_a_manager_completes_an_action()
    {
        var action = An.Incident().UnderInvestigation().WithAction(assignee: People.Worker).Build().Actions[0];

        Assert.True(Permissions.CanComplete(SignedIn.Worker, action));
        Assert.True(Permissions.CanComplete(SignedIn.Supervisor, action));
        Assert.False(Permissions.CanComplete(SignedIn.Reporter, action));
    }
}
