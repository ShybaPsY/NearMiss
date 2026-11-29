using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using NearMiss.Domain;
using NearMiss.Testing;

namespace NearMiss.IntegrationTests.Web;

[Collection(WebCollection.Name)]
public sealed class SecurityTests(WebFixture web) : IAsyncLifetime
{
    public Task InitializeAsync() => web.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Theory]
    [InlineData("/account/login")]
    [InlineData("/this-page-does-not-exist")]
    public async Task Every_response_carries_the_security_headers(string url)
    {
        var response = await web.NewBrowser().Client.GetAsync(url);

        Assert.Equal(
            "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data:; font-src 'self'; "
            + "connect-src 'self'; form-action 'self'; frame-ancestors 'none'; base-uri 'self'; object-src 'none'",
            Header(response, "Content-Security-Policy"));
        Assert.Equal("nosniff", Header(response, "X-Content-Type-Options"));
        Assert.Equal("DENY", Header(response, "X-Frame-Options"));
        Assert.Equal("same-origin", Header(response, "Referrer-Policy"));
        Assert.Equal("camera=(), microphone=(), geolocation=()", Header(response, "Permissions-Policy"));
        Assert.Equal("same-origin", Header(response, "Cross-Origin-Opener-Policy"));
    }

    [Theory]
    [InlineData("/this-page-does-not-exist")]
    [InlineData("/incidents/not-a-number")]
    [InlineData("/incidents/999")]
    public async Task Unknown_addresses_show_the_not_found_page(string url)
    {
        var browser = web.NewBrowser();
        await browser.SignInAsync(TestUsers.Sam);

        var page = await browser.GetAsync(url);

        Assert.Equal(HttpStatusCode.NotFound, page.Status);
        Assert.Equal("Not found", page.TextOf("h1"));
    }

    [Fact]
    public async Task Markup_typed_into_a_report_is_shown_as_text_and_never_runs()
    {
        var browser = web.NewBrowser();
        await browser.SignInAsync(TestUsers.Sam);
        const string title = "<script>alert('xss')</script>";
        var id = await web.SeedAsync(Incident.Report(
            An.Incident().WithTitle(title).Report with { Description = "<img src=x onerror=alert(1)>" },
            People.Reporter,
            TestClock.Now));

        var page = await browser.GetAsync($"/incidents/{id}");
        var html = await page.Response.Content.ReadAsStringAsync();

        Assert.Equal(title, page.TextOf("h1"));
        Assert.DoesNotContain(page.Document.Scripts, s => s.Text.Contains("alert", StringComparison.Ordinal));
        Assert.Empty(page.Document.QuerySelectorAll("img[onerror]"));
        Assert.Contains("&lt;script&gt;", html);
    }

    [Fact]
    public async Task Extra_form_fields_cannot_set_values_the_form_does_not_offer()
    {
        var browser = web.NewBrowser();
        await browser.SignInAsync(TestUsers.Rita);
        var form = await browser.GetAsync("/incidents/new");

        await browser.SubmitAsync(form, "#report-form", new()
        {
            ["Title"] = "Wet floor",
            ["Description"] = "Near the canteen",
            ["Type"] = "NearMiss",
            ["Severity"] = "Low",
            ["Location"] = "Canteen",
            ["OccurredAt"] = "2026-03-10T08:00",
            ["Id"] = "99",
            ["Status"] = "Closed",
            ["ReportedById"] = TestUsers.Ada.Id,
            ["RootCause"] = "Injected",
        });

        await using var db = web.Database.CreateContext();
        var saved = Assert.Single(db.Incidents);
        Assert.Equal(1, saved.Id);
        Assert.Equal(IncidentStatus.Reported, saved.Status);
        Assert.Equal(TestUsers.Rita.Id, saved.ReportedById);
        Assert.Null(saved.RootCause);
    }

    [Fact]
    public async Task A_deactivated_account_with_a_wrong_password_gets_the_usual_message()
    {
        await using (var db = web.Database.CreateContext())
        {
            (await db.Users.FindAsync(TestUsers.Walter.Id))!.IsActive = false;
            await db.SaveChangesAsync();
        }

        var browser = web.NewBrowser();
        var page = await browser.SubmitAsync(await browser.GetAsync("/account/login"), "#login-form", new()
        {
            ["Email"] = TestUsers.Walter.Email,
            ["Password"] = "not-the-password",
        });

        Assert.Contains("Wrong email or password.", page.Text);
        Assert.DoesNotContain("not active", page.Text);
    }

    [Fact]
    public async Task Sign_in_attempts_are_limited_per_address()
    {
        await using var app = web.WithWebHostBuilder(b => b.UseSetting("RateLimiting:SignInPerMinute", "3"));
        var browser = new Browser(app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }));
        var login = await browser.GetAsync("/account/login");
        var wrong = new Dictionary<string, string> { ["Email"] = TestUsers.Sam.Email, ["Password"] = "guess" };

        for (var attempt = 0; attempt < 3; attempt++)
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, (await browser.PostAsync(login, "#login-form", "/account/login", wrong)).StatusCode);
        }

        var blocked = await browser.PostAsync(login, "#login-form", "/account/login", wrong);

        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        Assert.Contains("Too many sign-in attempts", await blocked.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Behind_a_trusted_proxy_the_sign_in_cookie_is_https_only()
    {
        await using var app = web.WithWebHostBuilder(b => b.UseSetting("ReverseProxy:Enabled", "true"));
        var browser = new Browser(app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }));
        browser.Client.DefaultRequestHeaders.Add("X-Forwarded-Proto", "https");
        var login = await browser.GetAsync("/account/login");

        var response = await browser.PostAsync(login, "#login-form", "/account/login", new()
        {
            ["Email"] = TestUsers.Sam.Email,
            ["Password"] = TestUsers.Password,
        });

        Assert.Contains(AuthCookie(response), c => c.Contains("secure", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Without_a_trusted_proxy_forwarded_headers_are_ignored()
    {
        var browser = web.NewBrowser();
        browser.Client.DefaultRequestHeaders.Add("X-Forwarded-Proto", "https");
        var login = await browser.GetAsync("/account/login");

        var response = await browser.PostAsync(login, "#login-form", "/account/login", new()
        {
            ["Email"] = TestUsers.Sam.Email,
            ["Password"] = TestUsers.Password,
        });

        Assert.DoesNotContain(AuthCookie(response), c => c.Contains("secure", StringComparison.OrdinalIgnoreCase));
    }

    private static string? Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? string.Join(", ", values)
        : response.Content.Headers.TryGetValues(name, out var content) ? string.Join(", ", content)
        : null;

    private static List<string> AuthCookie(HttpResponseMessage response)
    {
        var cookies = response.Headers.TryGetValues("Set-Cookie", out var values) ? values : [];
        var auth = cookies.Where(c => c.StartsWith("nearmiss.auth=", StringComparison.Ordinal)).ToList();
        Assert.NotEmpty(auth);
        return auth;
    }
}
