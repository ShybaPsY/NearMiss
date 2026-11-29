using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NearMiss.Infrastructure.Identity;
using NearMiss.Infrastructure.Persistence;
using NearMiss.Infrastructure.Tenancy;

namespace NearMiss.Web.Security;

/// <summary>Adds the role and display name to the sign-in cookie.</summary>
public sealed class AppClaimsPrincipalFactory(
    UserManager<AppUser> userManager, IOptions<IdentityOptions> options, NearMissDbContext db)
    : UserClaimsPrincipalFactory<AppUser>(userManager, options)
{
    private readonly NearMissDbContext _db = db;

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(AppUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(ClaimTypes.Role, user.Role.ToString()));
        identity.AddClaim(new Claim(AppClaims.DisplayName, user.DisplayName));
        identity.AddClaim(new Claim(WorkspaceScope.ClaimType, user.WorkspaceId.ToString()));
        var workspace = await _db.Workspaces.AsNoTracking().FirstOrDefaultAsync(w => w.Id == user.WorkspaceId);
        if (workspace is not null)
        {
            identity.AddClaim(new Claim(AppClaims.WorkspaceKind, workspace.Kind.ToString()));
            identity.AddClaim(new Claim(AppClaims.WorkspaceName, workspace.Name));
            if (workspace.ExpiresAt is { } expires)
            {
                identity.AddClaim(new Claim(AppClaims.WorkspaceExpires, expires.ToString("O", CultureInfo.InvariantCulture)));
            }
        }

        return identity;
    }
}
