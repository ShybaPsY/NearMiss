using System.Net;

namespace NearMiss.IntegrationTests.Web;

[Collection(WebCollection.Name)]
public sealed class AuthenticationTests(WebFixture web) : IAsyncLifetime
{
    public Task InitializeAsync() => web.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Pages_ask_for_a_sign_in_first()
    {
        var response = await web.NewBrowser().Client.GetAsync("/incidents");

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Equal("/account/login?ReturnUrl=%2Fincidents", response.Headers.Location!.PathAndQuery);
    }

    [Fact]
    public async Task The_health_check_is_public()
    {
        var response = await web.NewBrowser().Client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Signing_in_returns_to_the_page_asked_for()
    {
        var browser = web.NewBrowser();
        var login = await browser.GetAsync("/incidents");

        var page = await browser.SubmitAsync(login, "#login-form", new()
        {
            ["Email"] = TestUsers.Sam.Email,
            ["Password"] = TestUsers.Password,
        });

        Assert.Equal("/incidents", page.Path);
        Assert.Contains("Sam Supervisor", page.TextOf("#current-user"));
    }

    [Fact]
    public async Task A_wrong_password_is_refused_without_saying_which_part_was_wrong()
    {
        var browser = web.NewBrowser();

        var page = await browser.SubmitAsync(await browser.GetAsync("/account/login"), "#login-form", new()
        {
            ["Email"] = TestUsers.Sam.Email,
            ["Password"] = "not-the-password",
        });

        Assert.StartsWith("/account/login", page.Path);
        Assert.Contains("Wrong email or password.", page.Text);
    }

    [Fact]
    public async Task Only_local_return_addresses_are_followed()
    {
        var browser = web.NewBrowser();
        var login = await browser.GetAsync("/account/login?ReturnUrl=https%3A%2F%2Fevil.example%2F");

        var page = await browser.SubmitAsync(login, "#login-form", new()
        {
            ["Email"] = TestUsers.Sam.Email,
            ["Password"] = TestUsers.Password,
        });

        Assert.Equal("/", page.Path);
    }

    [Fact]
    public async Task Signing_out_ends_the_session()
    {
        var browser = web.NewBrowser();
        await browser.SignInAsync(TestUsers.Rita);
        var home = await browser.GetAsync("/");

        await browser.SubmitAsync(home, "#sign-out-form");

        var response = await browser.Client.GetAsync("/incidents");
        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
    }

    [Fact]
    public async Task Forms_without_the_antiforgery_token_are_rejected()
    {
        var browser = web.NewBrowser();
        await browser.SignInAsync(TestUsers.Rita);

        var response = await browser.PostWithoutTokenAsync("/incidents/new", new()
        {
            ["Title"] = "Forged",
            ["Description"] = "Sent from another site",
            ["Location"] = "Nowhere",
            ["Type"] = "NearMiss",
            ["Severity"] = "Low",
            ["OccurredAt"] = "2026-03-10T08:00",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Too_many_wrong_passwords_lock_the_account()
    {
        var browser = web.NewBrowser();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await browser.SubmitAsync(await browser.GetAsync("/account/login"), "#login-form", new()
            {
                ["Email"] = TestUsers.Walter.Email,
                ["Password"] = "guess-" + attempt,
            });
        }

        var page = await browser.SubmitAsync(await browser.GetAsync("/account/login"), "#login-form", new()
        {
            ["Email"] = TestUsers.Walter.Email,
            ["Password"] = TestUsers.Password,
        });

        Assert.Contains("This account is locked for a few minutes", page.Text);
    }

    [Fact]
    public async Task A_deactivated_account_cannot_sign_in()
    {
        await using (var db = web.Database.CreateContext())
        {
            var user = await db.Users.FindAsync(TestUsers.Walter.Id);
            user!.IsActive = false;
            await db.SaveChangesAsync();
        }

        var browser = web.NewBrowser();
        var page = await browser.SubmitAsync(await browser.GetAsync("/account/login"), "#login-form", new()
        {
            ["Email"] = TestUsers.Walter.Email,
            ["Password"] = TestUsers.Password,
        });

        Assert.Contains("This account is not active.", page.Text);
    }

    [Fact]
    public async Task People_without_the_admin_role_cannot_manage_users()
    {
        var browser = web.NewBrowser();
        await browser.SignInAsync(TestUsers.Sam);

        var page = await browser.GetAsync("/admin/users");

        Assert.Equal(HttpStatusCode.Forbidden, page.Status);
        Assert.Contains("You are not allowed", page.Text);
    }
}
