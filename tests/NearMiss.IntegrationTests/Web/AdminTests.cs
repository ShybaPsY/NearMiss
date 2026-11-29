using System.Net;

namespace NearMiss.IntegrationTests.Web;

[Collection(WebCollection.Name)]
public sealed class AdminTests(WebFixture web) : IAsyncLifetime
{
    public Task InitializeAsync() => web.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task An_admin_creates_an_account_that_can_sign_in()
    {
        var admin = web.NewBrowser();
        await admin.SignInAsync(TestUsers.Ada);
        var form = await admin.GetAsync("/admin/users/new");

        var page = await admin.SubmitAsync(form, "#create-user-form", new()
        {
            ["DisplayName"] = "Nina Newcomer",
            ["Email"] = "nina@nearmiss.test",
            ["Role"] = "Supervisor",
            ["Password"] = "Brand-new-pass-1",
        });

        Assert.Equal("/admin/users", page.Path);
        Assert.Contains("Nina Newcomer", page.TextOf("#users"));
        var nina = web.NewBrowser();
        await nina.SignInAsync(new TestUser("?", "nina@nearmiss.test", "Nina Newcomer", Application.Users.Role.Supervisor), "Brand-new-pass-1");
    }

    [Fact]
    public async Task A_weak_password_is_refused()
    {
        var admin = web.NewBrowser();
        await admin.SignInAsync(TestUsers.Ada);
        var form = await admin.GetAsync("/admin/users/new");

        var page = await admin.SubmitAsync(form, "#create-user-form", new()
        {
            ["DisplayName"] = "Nina Newcomer",
            ["Email"] = "nina@nearmiss.test",
            ["Role"] = "Reporter",
            ["Password"] = "short",
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, page.Status);
        Assert.Contains("Passwords must be at least 10 characters.", page.Text);
    }

    [Fact]
    public async Task An_admin_changes_a_role()
    {
        var admin = web.NewBrowser();
        await admin.SignInAsync(TestUsers.Ada);
        var page = await admin.GetAsync("/admin/users");

        page = await admin.SubmitAsync(page, $"#role-form-{TestUsers.Walter.Id}", new() { ["Role"] = "Supervisor" });

        Assert.Contains("Walter Worker is now Supervisor.", page.TextOf(".alert-success"));
        await using var db = web.Database.CreateContext();
        Assert.Equal(Application.Users.Role.Supervisor, (await db.Users.FindAsync(TestUsers.Walter.Id))!.Role);
    }

    [Fact]
    public async Task A_deactivated_person_is_signed_out_and_cannot_come_back()
    {
        var walter = web.NewBrowser();
        await walter.SignInAsync(TestUsers.Walter);
        var admin = web.NewBrowser();
        await admin.SignInAsync(TestUsers.Ada);
        var page = await admin.GetAsync("/admin/users");

        page = await admin.SubmitAsync(page, $"#deactivate-form-{TestUsers.Walter.Id}");

        Assert.Contains("Walter Worker can no longer sign in.", page.TextOf(".alert-success"));
        // The cookie is re-checked when a request comes later than it was issued; the test clock stands still.
        web.Time.Advance(TimeSpan.FromSeconds(1));
        var response = await walter.Client.GetAsync("/");
        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.StartsWith("/account/login", response.Headers.Location!.PathAndQuery);
    }

    [Fact]
    public async Task An_admin_cannot_lock_themselves_out()
    {
        var admin = web.NewBrowser();
        await admin.SignInAsync(TestUsers.Ada);
        var page = await admin.GetAsync("/admin/users");

        Assert.Null(page.Document.QuerySelector($"#deactivate-form-{TestUsers.Ada.Id}"));
        var response = await admin.PostAsync(page, "#sign-out-form", $"/admin/users/{TestUsers.Ada.Id}/deactivate", []);

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        page = await admin.GetAsync("/admin/users");
        Assert.Contains("You cannot deactivate or demote your own account.", page.TextOf(".alert-danger"));
    }
}
