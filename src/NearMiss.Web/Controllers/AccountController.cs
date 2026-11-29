using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using NearMiss.Infrastructure.Identity;
using NearMiss.Web.Models;
using NearMiss.Web.Security;
using NearMiss.Web.Setup;

namespace NearMiss.Web.Controllers;

[AllowAnonymous]
[Route("account")]
public sealed class AccountController(
    AppSignInManager signIn,
    UserManager<AppUser> users,
    TestSpaces spaces,
    SiteTime site,
    IOptions<DemoOptions> demo) : Controller
{
    private readonly AppSignInManager _signIn = signIn;
    private readonly UserManager<AppUser> _users = users;
    private readonly TestSpaces _spaces = spaces;
    private readonly SiteTime _site = site;
    private readonly DemoOptions _demo = demo.Value;

    private bool DemoTermsAccepted => Request.Cookies.ContainsKey(DemoOptions.TermsCookie);

    [HttpGet("login")]
    public IActionResult Login(string? returnUrl) => LoginView(new LoginForm { ReturnUrl = returnUrl });

    [HttpPost("login")]
    [EnableRateLimiting(RateLimits.SignIn)]
    public async Task<IActionResult> Login(LoginForm form)
    {
        if (!ModelState.IsValid)
        {
            return LoginView(form, StatusCodes.Status422UnprocessableEntity);
        }

        var result = await _signIn.PasswordSignInAsync(form.Email!, form.Password!, isPersistent: false, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            return LocalRedirect(Url.IsLocalUrl(form.ReturnUrl) ? form.ReturnUrl! : "/");
        }

        // Identity reports "not allowed" before it looks at the password; say so only to someone
        // who knows the password, so the message cannot be used to find deactivated accounts.
        var inactive = result.IsNotAllowed
            && await _users.FindByEmailAsync(form.Email!) is { } user
            && await _users.CheckPasswordAsync(user, form.Password!);
        ModelState.AddModelError(string.Empty, result.IsLockedOut
            ? "This account is locked for a few minutes after too many wrong passwords."
            : inactive ? "This account is not active. Ask an admin to turn it back on." : "Wrong email or password.");
        form.Password = null;
        return LoginView(form, StatusCodes.Status422UnprocessableEntity);
    }

    /// <summary>
    /// One-click sign-in for the shared sample people; exists only in the demo. The first time,
    /// the browser must accept the demo terms, and a cookie remembers that it did.
    /// </summary>
    [HttpPost("demo")]
    [EnableRateLimiting(RateLimits.SignIn)]
    public async Task<IActionResult> Demo(string email, bool accept)
    {
        if (!_demo.Enabled || AccountSeeder.DemoPeople.All(p => p.Email != email)
            || await _users.FindByEmailAsync(email) is not { } user || !await _signIn.CanSignInAsync(user))
        {
            return NotFound();
        }

        if (!accept && !DemoTermsAccepted)
        {
            TempData[Flash.Error] = "Read the demo terms and tick the box before using a sample account.";
            return RedirectToAction(nameof(Login));
        }

        if (accept)
        {
            Response.Cookies.Append(DemoOptions.TermsCookie, "accepted", new CookieOptions
            {
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Secure = Request.IsHttps,
                MaxAge = TimeSpan.FromDays(365),
            });
        }

        await _signIn.SignInAsync(user, isPersistent: false);
        return LocalRedirect("/");
    }

    [HttpGet("register")]
    public IActionResult Register() => _demo.Enabled ? View(new RegisterForm()) : NotFound();

    /// <summary>Creates a private test space whose owner is the person signing up (demo only).</summary>
    [HttpPost("register")]
    [EnableRateLimiting(RateLimits.SignIn)]
    public async Task<IActionResult> Register(RegisterForm form, CancellationToken cancellationToken)
    {
        if (!_demo.Enabled)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var result = await _spaces.CreateAsync(form, cancellationToken);
            if (result.Owner is { } owner)
            {
                await _signIn.SignInAsync(owner, isPersistent: false);
                var ends = _site.FormatDay(result.EndsAt!.Value);
                TempData[Flash.Success] = $"Your test space is ready. Only the people you add can see it, until {ends}.";
                return LocalRedirect("/");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }
        }

        form.Password = null;
        var view = View(form);
        view.StatusCode = StatusCodes.Status422UnprocessableEntity;
        return view;
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await _signIn.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    private ViewResult LoginView(LoginForm form, int status = StatusCodes.Status200OK)
    {
        var view = View(nameof(Login), new LoginPage(form, _demo.Enabled ? AccountSeeder.DemoPeople : [], !DemoTermsAccepted));
        view.StatusCode = status;
        return view;
    }
}
