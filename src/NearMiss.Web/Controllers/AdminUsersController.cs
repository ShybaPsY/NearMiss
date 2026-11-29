using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NearMiss.Application.Users;
using NearMiss.Infrastructure.Identity;
using NearMiss.Infrastructure.Tenancy;
using NearMiss.Web.Models;
using NearMiss.Web.Security;
using NearMiss.Web.Setup;

namespace NearMiss.Web.Controllers;

[Authorize(Policy = Policies.Admin)]
[Route("admin/users")]
public sealed class AdminUsersController(UserManager<AppUser> users, WorkspaceScope workspace, IOptions<DemoOptions> demo)
    : AppController
{
    private const string NotOnYourself = "You cannot deactivate or demote your own account.";
    private const string SampleAccount =
        "The sample accounts cannot be changed. Create a private test space to manage your own people.";

    private readonly UserManager<AppUser> _users = users;
    private readonly WorkspaceScope _workspace = workspace;
    private readonly string[] _lockedEmails = demo.Value.Enabled ? [.. AccountSeeder.DemoPeople.Select(p => p.Email)] : [];

    /// <summary>Admins manage the people of their own workspace only.</summary>
    private Guid Workspace => _workspace.Current ?? throw new InvalidOperationException("The admin has no workspace.");

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var me = Me.Id;
        var workspace = Workspace;
        var locked = _lockedEmails;
        var rows = await _users.Users
            .Where(u => u.WorkspaceId == workspace)
            .OrderBy(u => u.DisplayName)
            .Select(u => new UserRow(
                u.Id, u.DisplayName, u.Email ?? string.Empty, u.Role, u.IsActive, u.Id == me,
                u.WorkspaceId == Infrastructure.Tenancy.Workspace.SampleId && locked.Contains(u.Email!)))
            .ToListAsync(cancellationToken);
        return View(rows);
    }

    [HttpGet("new")]
    public IActionResult Create() => View(new CreateUserForm { Role = Role.Reporter });

    [HttpPost("new")]
    public async Task<IActionResult> Create(CreateUserForm form)
    {
        if (!ModelState.IsValid)
        {
            return Unprocessable(nameof(Create), form);
        }

        var user = new AppUser
        {
            UserName = form.Email!.Trim(),
            Email = form.Email.Trim(),
            EmailConfirmed = true,
            DisplayName = form.DisplayName!.Trim(),
            Role = form.Role!.Value,
            WorkspaceId = Workspace,
        };
        var result = await _users.CreateAsync(user, form.Password!);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return Unprocessable(nameof(Create), form);
        }

        TempData[Flash.Success] = $"{user.DisplayName} can now sign in as {user.Role}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id}/role")]
    public Task<IActionResult> ChangeRole(string id, Role role) =>
        ChangeAsync(id, user => user.Role = role, user => $"{user.DisplayName} is now {user.Role}.");

    [HttpPost("{id}/deactivate")]
    public Task<IActionResult> Deactivate(string id) =>
        ChangeAsync(id, user => user.IsActive = false, user => $"{user.DisplayName} can no longer sign in.");

    [HttpPost("{id}/activate")]
    public Task<IActionResult> Activate(string id) =>
        ChangeAsync(id, user => user.IsActive = true, user => $"{user.DisplayName} can sign in again.");

    /// <summary>
    /// Applies a change and renews the security stamp, which ends the person's current sessions
    /// at their next request, so a new role or a deactivation takes effect at once.
    /// </summary>
    private async Task<IActionResult> ChangeAsync(string id, Action<AppUser> change, Func<AppUser, string> done)
    {
        if (id == Me.Id)
        {
            TempData[Flash.Error] = NotOnYourself;
            return RedirectToAction(nameof(Index));
        }

        var user = await _users.FindByIdAsync(id);
        if (user is null || user.WorkspaceId != Workspace)
        {
            return NotFound();
        }

        if (user.WorkspaceId == Infrastructure.Tenancy.Workspace.SampleId && _lockedEmails.Contains(user.Email))
        {
            TempData[Flash.Error] = SampleAccount;
            return RedirectToAction(nameof(Index));
        }

        change(user);
        await _users.UpdateAsync(user);
        await _users.UpdateSecurityStampAsync(user);
        TempData[Flash.Success] = done(user);
        return RedirectToAction(nameof(Index));
    }
}
