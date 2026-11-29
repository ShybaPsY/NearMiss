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
    IOptions<DemoOptions> demo) : Controller
{
    private readonly AppSignInManager _signIn = signIn;
    private readonly UserManager<AppUser> _users = users;
    private readonly DemoOptions _demo = demo.Value;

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

    /// <summary>One-click sign-in for the demo people; exists only while the demo is switched on.</summary>
    [HttpPost("demo")]
    [EnableRateLimiting(RateLimits.SignIn)]
    public async Task<IActionResult> Demo(string email)
    {
        if (!_demo.Enabled || AccountSeeder.DemoPeople.All(p => p.Email != email)
            || await _users.FindByEmailAsync(email) is not { } user || !await _signIn.CanSignInAsync(user))
        {
            return NotFound();
        }

        await _signIn.SignInAsync(user, isPersistent: false);
        return LocalRedirect("/");
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await _signIn.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    private ViewResult LoginView(LoginForm form, int status = StatusCodes.Status200OK)
    {
        var view = View(nameof(Login), new LoginPage(form, _demo.Enabled ? AccountSeeder.DemoPeople : []));
        view.StatusCode = status;
        return view;
    }
}
