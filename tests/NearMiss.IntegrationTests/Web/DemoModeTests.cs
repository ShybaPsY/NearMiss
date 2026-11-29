using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using NearMiss.Application.Users;
using NearMiss.Domain;
using NearMiss.Infrastructure.Tenancy;
using NearMiss.Testing;
using NearMiss.Web.Setup;

namespace NearMiss.IntegrationTests.Web;

/// <summary>The public demo: a shared sample space, private test spaces, terms, resets and clean-up.</summary>
[Collection(WebCollection.Name)]
public sealed class DemoModeTests(WebFixture web) : IAsyncLifetime
{
    private const string Sam = "sam@nearmiss.demo";
    private const string Ada = "ada@nearmiss.demo";

    public Task InitializeAsync() => web.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Every_page_says_it_is_a_demo_and_asks_search_engines_to_stay_away()
    {
        await using var demo = DemoApp();

        var response = await Browse(demo).Client.GetAsync("/account/login");
        var page = await Browse(demo).GetAsync("/account/login");

        Assert.Contains("demo", page.TextOf(".demo-banner"), StringComparison.OrdinalIgnoreCase);
        Assert.Equal("noindex, nofollow", string.Join(", ", response.Headers.GetValues("X-Robots-Tag")));
        Assert.NotNull(page.Document.QuerySelector("meta[name=robots][content='noindex, nofollow']"));
    }

    [Fact]
    public async Task A_real_installation_has_no_banner_and_no_sign_up()
    {
        var browser = web.NewBrowser();

        var login = await browser.GetAsync("/account/login");
        var register = await browser.GetAsync("/account/register");

        Assert.Null(login.Document.QuerySelector(".demo-banner"));
        Assert.False(login.Response.Headers.Contains("X-Robots-Tag"));
        Assert.Equal(HttpStatusCode.NotFound, register.Status);
    }

    [Fact]
    public async Task Sample_accounts_ask_for_the_terms_the_first_time_only()
    {
        await using var demo = DemoApp();
        var browser = Browse(demo);
        var login = await browser.GetAsync("/account/login");
        Assert.NotNull(login.Document.QuerySelector("#demo-form input[name=accept]"));

        var refused = await browser.SubmitAsync(login, "#demo-form", new() { ["email"] = Sam });
        Assert.StartsWith("/account/login", refused.Path);
        Assert.Contains("Read the demo terms", refused.TextOf(".alert-danger"));

        var home = await browser.SubmitAsync(refused, "#demo-form", new() { ["email"] = Sam, ["accept"] = "true" });
        Assert.Contains("Sam Supervisor", home.TextOf("#current-user"));
        await browser.SubmitAsync(home, "#sign-out-form");

        login = await browser.GetAsync("/account/login");
        Assert.Null(login.Document.QuerySelector("#demo-form input[name=accept]"));
        home = await browser.SubmitAsync(login, "#demo-form", new() { ["email"] = Sam });
        Assert.Contains("Sam Supervisor", home.TextOf("#current-user"));
    }

    [Fact]
    public async Task Creating_a_test_space_needs_the_terms()
    {
        await using var demo = DemoApp();
        var browser = Browse(demo);
        var form = await browser.GetAsync("/account/register");

        var page = await browser.SubmitAsync(form, "#register-form", (Registration("nina@example.com") with { AcceptTerms = false }).Fields());

        Assert.Equal(HttpStatusCode.UnprocessableEntity, page.Status);
        Assert.Contains("Read the terms above and tick the box to continue.", page.Text);
        await using var db = web.Database.CreateContext();
        Assert.False(await db.Users.AnyAsync(u => u.Email == "nina@example.com"));
    }

    [Fact]
    public async Task A_new_test_space_can_start_with_the_sample_incidents()
    {
        await using var demo = DemoApp();
        var browser = Browse(demo);

        var home = await RegisterAsync(browser, Registration("nina@example.com"));

        Assert.Contains("Nina Newcomer", home.TextOf("#current-user"));
        Assert.Contains("Private test space", home.TextOf(".demo-banner"));
        Assert.Contains("Apr 9, 2026", home.TextOf(".demo-banner"));
        Assert.Equal(10, (await browser.GetAsync("/incidents")).Document.QuerySelectorAll("#incidents tbody tr").Length);
        Assert.Equal(5, (await browser.GetAsync("/admin/users")).Document.QuerySelectorAll("#users tbody tr").Length);
        await using var db = web.Database.CreateContext();
        Assert.Equal(web.Time.GetUtcNow(), (await db.Users.SingleAsync(u => u.Email == "nina@example.com")).TermsAcceptedAt);
    }

    [Fact]
    public async Task A_new_test_space_can_start_empty()
    {
        await using var demo = DemoApp();
        var browser = Browse(demo);

        await RegisterAsync(browser, Registration("nina@example.com") with { StartWithSamples = false });

        Assert.Contains("No incidents match", (await browser.GetAsync("/incidents")).Text);
        Assert.Single((await browser.GetAsync("/admin/users")).Document.QuerySelectorAll("#users tbody tr"));
    }

    [Fact]
    public async Task Test_spaces_and_the_sample_space_cannot_see_each_other()
    {
        await using var demo = DemoApp();
        var nina = Browse(demo);
        await RegisterAsync(nina, Registration("nina@example.com") with { StartWithSamples = false });
        var report = await nina.GetAsync("/incidents/new");
        var mine = await nina.SubmitAsync(report, "#report-form", new()
        {
            ["Title"] = "Private matter",
            ["Description"] = "Only for Nina",
            ["Type"] = "NearMiss",
            ["Severity"] = "Low",
            ["Location"] = "Home office",
            ["OccurredAt"] = "2026-03-10T08:00",
        });
        var sam = await SampleSignInAsync(demo, Sam);

        Assert.Equal(HttpStatusCode.NotFound, (await sam.GetAsync(mine.Path)).Status);
        Assert.DoesNotContain("Private matter", (await sam.GetAsync("/incidents")).Text);
        Assert.Equal(HttpStatusCode.NotFound, (await nina.GetAsync("/incidents/1")).Status);
        var people = await nina.GetAsync("/admin/users");
        Assert.DoesNotContain("Sam Supervisor", people.Text);
        var samId = await UserIdAsync(Sam);
        var response = await nina.PostAsync(people, "#sign-out-form", $"/admin/users/{samId}/deactivate", []);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task The_sample_accounts_cannot_be_changed()
    {
        await using var demo = DemoApp();
        var ada = await SampleSignInAsync(demo, Ada);
        var samId = await UserIdAsync(Sam);
        var people = await ada.GetAsync("/admin/users");

        Assert.Null(people.Document.QuerySelector($"#role-form-{samId}"));
        await ada.PostAsync(people, "#sign-out-form", $"/admin/users/{samId}/deactivate", []);

        people = await ada.GetAsync("/admin/users");
        Assert.Contains("The sample accounts cannot be changed.", people.TextOf(".alert-danger"));
    }

    [Fact]
    public async Task Resetting_the_sample_space_keeps_the_test_spaces()
    {
        await using var demo = DemoApp();
        var nina = Browse(demo);
        await RegisterAsync(nina, Registration("nina@example.com"));
        var sam = await SampleSignInAsync(demo, Sam);
        var report = await sam.GetAsync("/incidents/new");
        await sam.SubmitAsync(report, "#report-form", new()
        {
            ["Title"] = "Visitor note",
            ["Description"] = "Left by a visitor",
            ["Type"] = "NearMiss",
            ["Severity"] = "Low",
            ["Location"] = "Lobby",
            ["OccurredAt"] = "2026-03-10T08:00",
        });

        await using (var scope = demo.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<DemoSeeder>().ResetSampleAsync(CancellationToken.None);
        }

        await using var sample = web.Database.CreateContext(Workspace.SampleId);
        Assert.Equal(10, await sample.Incidents.CountAsync());
        Assert.False(await sample.Incidents.AnyAsync(i => i.Title == "Visitor note"));
        Assert.Equal(10, (await nina.GetAsync("/incidents")).Document.QuerySelectorAll("#incidents tbody tr").Length);
    }

    [Fact]
    public async Task Expired_test_spaces_are_deleted_with_everything_in_them()
    {
        await using var demo = DemoApp();
        var nina = Browse(demo);
        await RegisterAsync(nina, Registration("nina@example.com"));
        Guid space;
        await using (var db = web.Database.CreateContext())
        {
            space = (await db.Users.SingleAsync(u => u.Email == "nina@example.com")).WorkspaceId;
        }

        await using (var scope = demo.Services.CreateAsyncScope())
        {
            var seeder = scope.ServiceProvider.GetRequiredService<DemoSeeder>();
            Assert.Equal(0, await seeder.DeleteExpiredSpacesAsync(TestClock.Now.AddDays(29), CancellationToken.None));
            Assert.Equal(1, await seeder.DeleteExpiredSpacesAsync(TestClock.Now.AddDays(31), CancellationToken.None));
        }

        await using var check = web.Database.CreateContext(space);
        Assert.False(await check.Workspaces.AnyAsync(w => w.Id == space));
        Assert.False(await check.Users.AnyAsync(u => u.WorkspaceId == space));
        Assert.Equal(0, await check.Incidents.CountAsync());
        web.Time.Advance(TimeSpan.FromSeconds(1));
        var response = await nina.Client.GetAsync("/");
        Assert.StartsWith("/account/login", response.Headers.Location!.PathAndQuery);
    }

    [Fact]
    public async Task The_sample_space_resets_itself_on_schedule()
    {
        var clock = new FakeTimeProvider(TestClock.Now);
        await using var demo = DemoApp(("Demo:ResetEvery", "01:00:00"), clock: clock);
        var sam = await SampleSignInAsync(demo, Sam);
        var report = await sam.GetAsync("/incidents/new");
        await sam.SubmitAsync(report, "#report-form", new()
        {
            ["Title"] = "Visitor note",
            ["Description"] = "Left by a visitor",
            ["Type"] = "NearMiss",
            ["Severity"] = "Low",
            ["Location"] = "Lobby",
            ["OccurredAt"] = "2026-03-10T08:00",
        });

        clock.Advance(TimeSpan.FromHours(1));

        await using var sample = web.Database.CreateContext(Workspace.SampleId);
        for (var attempt = 0; attempt < 50 && await sample.Incidents.AnyAsync(i => i.Title == "Visitor note"); attempt++)
        {
            await Task.Delay(100);
        }

        Assert.False(await sample.Incidents.AnyAsync(i => i.Title == "Visitor note"));
    }

    [Fact]
    public async Task Sign_up_closes_when_there_are_too_many_test_spaces()
    {
        await using var demo = DemoApp(("Demo:MaxPrivateSpaces", "1"));
        await RegisterAsync(Browse(demo), Registration("nina@example.com"));
        var browser = Browse(demo);
        var form = await browser.GetAsync("/account/register");

        var page = await browser.SubmitAsync(form, "#register-form", Registration("otto@example.com").Fields());

        Assert.Equal(HttpStatusCode.UnprocessableEntity, page.Status);
        Assert.Contains("too many test spaces", page.Text);
    }

    private WebApplicationFactory<Program> DemoApp(params (string Key, string Value)[] settings) => DemoApp(settings, null);

    private WebApplicationFactory<Program> DemoApp((string Key, string Value) setting, FakeTimeProvider clock) =>
        DemoApp([setting], clock);

    private WebApplicationFactory<Program> DemoApp((string Key, string Value)[] settings, FakeTimeProvider? clock) =>
        web.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Demo:Enabled", "true");
            foreach (var (key, value) in settings)
            {
                builder.UseSetting(key, value);
            }

            if (clock is not null)
            {
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<TimeProvider>();
                    services.AddSingleton<TimeProvider>(clock);
                });
            }
        });

    private static Browser Browse(WebApplicationFactory<Program> app) =>
        new(app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }));

    private static async Task<Browser> SampleSignInAsync(WebApplicationFactory<Program> app, string email)
    {
        var browser = Browse(app);
        var login = await browser.GetAsync("/account/login");
        var home = await browser.SubmitAsync(login, "#demo-form", new() { ["email"] = email, ["accept"] = "true" });
        Assert.NotNull(home.Document.QuerySelector("#current-user"));
        return browser;
    }

    private static async Task<Page> RegisterAsync(Browser browser, SignUp signUp)
    {
        var form = await browser.GetAsync("/account/register");
        var home = await browser.SubmitAsync(form, "#register-form", signUp.Fields());
        Assert.Equal("/", home.Path);
        return home;
    }

    private async Task<string> UserIdAsync(string email)
    {
        await using var db = web.Database.CreateContext();
        return (await db.Users.SingleAsync(u => u.Email == email)).Id;
    }

    private static SignUp Registration(string email) => new("Nina Newcomer", email, "Nina-test-space-1", "Nina's workshop", true, true);

    private sealed record SignUp(string Name, string Email, string Password, string SpaceName, bool StartWithSamples, bool AcceptTerms)
    {
        public Dictionary<string, string> Fields() => new()
        {
            ["DisplayName"] = Name,
            ["Email"] = Email,
            ["Password"] = Password,
            ["SpaceName"] = SpaceName,
            ["StartWithSamples"] = StartWithSamples ? "true" : "false",
            ["AcceptTerms"] = AcceptTerms ? "true" : "false",
        };
    }
}
