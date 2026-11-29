using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NearMiss.Application.Users;
using NearMiss.Domain;
using NearMiss.Infrastructure.Identity;
using NearMiss.Infrastructure.Tenancy;
using NearMiss.Web.Setup;

namespace NearMiss.IntegrationTests.Web;

[Collection(WebCollection.Name)]
public sealed class DemoSeederTests(WebFixture web) : IAsyncLifetime
{
    public Task InitializeAsync() => web.Database.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Resetting_the_sample_space_always_gives_the_same_sample_data()
    {
        await SeedDemoAsync();
        await SeedDemoAsync();

        await using var db = web.Database.CreateContext(Workspace.SampleId);
        Assert.Equal(5, await db.Users.CountAsync(u => u.WorkspaceId == Workspace.SampleId));
        var statuses = await db.Incidents.GroupBy(i => i.Status).ToDictionaryAsync(g => g.Key, g => g.Count());
        Assert.Equal(3, statuses[IncidentStatus.Reported]);
        Assert.Equal(5, statuses[IncidentStatus.UnderInvestigation]);
        Assert.Equal(2, statuses[IncidentStatus.Closed]);
    }

    [Fact]
    public async Task A_sample_address_used_outside_the_sample_space_is_taken_back()
    {
        await using (var db = web.Database.CreateContext())
        {
            db.Users.Add(new AppUser
            {
                UserName = "ada@nearmiss.demo",
                NormalizedUserName = "ADA@NEARMISS.DEMO",
                Email = "ada@nearmiss.demo",
                NormalizedEmail = "ADA@NEARMISS.DEMO",
                DisplayName = "Ada from before workspaces",
                WorkspaceId = Workspace.DefaultId,
            });
            await db.SaveChangesAsync();
        }

        await SeedDemoAsync();

        await using var check = web.Database.CreateContext();
        var ada = await check.Users.SingleAsync(u => u.Email == "ada@nearmiss.demo");
        Assert.Equal(Workspace.SampleId, ada.WorkspaceId);
        Assert.Equal("Ada Admin", ada.DisplayName);
    }

    [Fact]
    public async Task Demo_people_sign_in_with_the_demo_password()
    {
        await SeedDemoAsync();
        var browser = web.NewBrowser();

        await browser.SignInAsync(new TestUser("", "sam@nearmiss.demo", "Sam Supervisor", Role.Supervisor), new DemoOptions().Password);

        var dashboard = await browser.GetAsync("/");
        Assert.Contains("Sam Supervisor", dashboard.TextOf("#current-user"));
    }

    [Fact]
    public async Task One_click_demo_sign_in_exists_only_when_the_demo_is_on()
    {
        await SeedDemoAsync();
        var browser = web.NewBrowser();
        var login = await browser.GetAsync("/account/login");

        var response = await browser.PostAsync(login, "#login-form", "/account/demo", new() { ["email"] = "sam@nearmiss.demo" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Null(login.Document.QuerySelector(".demo-people"));
    }

    private async Task SeedDemoAsync()
    {
        await using var scope = web.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DemoSeeder>().ResetSampleAsync(CancellationToken.None);
    }
}
