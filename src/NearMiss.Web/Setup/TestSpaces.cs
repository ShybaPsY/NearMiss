using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NearMiss.Application.Users;
using NearMiss.Domain;
using NearMiss.Infrastructure.Identity;
using NearMiss.Infrastructure.Persistence;
using NearMiss.Infrastructure.Tenancy;
using NearMiss.Web.Models;

namespace NearMiss.Web.Setup;

public sealed record SignUpResult(AppUser? Owner, DateTimeOffset? EndsAt, IReadOnlyList<string> Errors);

/// <summary>Private test spaces of the demo: created on sign-up, owned by the person who signed up.</summary>
public sealed class TestSpaces(
    NearMissDbContext db,
    UserManager<AppUser> users,
    DemoSeeder seeder,
    TimeProvider time,
    IOptions<DemoOptions> options)
{
    private readonly NearMissDbContext _db = db;
    private readonly UserManager<AppUser> _users = users;
    private readonly DemoSeeder _seeder = seeder;
    private readonly TimeProvider _time = time;
    private readonly DemoOptions _options = options.Value;

    /// <summary>Creates the space and its owner (an admin) in one transaction: both, or neither.</summary>
    public async Task<SignUpResult> CreateAsync(RegisterForm form, CancellationToken cancellationToken)
    {
        var now = _time.GetUtcNow();
        var live = await _db.Workspaces.CountAsync(w => w.Kind == WorkspaceKind.Private && w.ExpiresAt > now, cancellationToken);
        if (live >= _options.MaxPrivateSpaces)
        {
            return new(null, null, ["There are too many test spaces right now. Try again in a few days, or use the shared sample accounts."]);
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var space = new Workspace
        {
            Id = Guid.CreateVersion7(now),
            Name = form.SpaceName!.Trim(),
            Kind = WorkspaceKind.Private,
            CreatedAt = now,
            ExpiresAt = now.AddDays(_options.PrivateSpaceDays),
        };
        _db.Workspaces.Add(space);
        await _db.SaveChangesAsync(cancellationToken);

        var email = form.Email!.Trim();
        var owner = new AppUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            DisplayName = form.DisplayName!.Trim(),
            Role = Role.Admin,
            WorkspaceId = space.Id,
            TermsAcceptedAt = now,
        };
        var created = await _users.CreateAsync(owner, form.Password!);
        if (!created.Succeeded)
        {
            return new(null, null, [.. created.Errors.Select(e => e.Description)]);
        }

        if (form.StartWithSamples)
        {
            await _seeder.AddSampleIncidentsAsync(space.Id, new Actor(owner.Id, owner.DisplayName), cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return new(owner, space.ExpiresAt, []);
    }
}
