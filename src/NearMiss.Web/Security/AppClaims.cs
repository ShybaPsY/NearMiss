using System.Globalization;
using System.Security.Claims;
using NearMiss.Application.Users;
using NearMiss.Infrastructure.Tenancy;

namespace NearMiss.Web.Security;

public static class AppClaims
{
    public const string DisplayName = "nearmiss:display_name";
    public const string WorkspaceKind = "nearmiss:workspace_kind";
    public const string WorkspaceName = "nearmiss:workspace_name";
    public const string WorkspaceExpires = "nearmiss:workspace_expires";

    /// <summary>The kind, name and end of the signed-in person's workspace, for the demo banner.</summary>
    public static WorkspaceInfo? Workspace(this ClaimsPrincipal principal) =>
        Enum.TryParse<WorkspaceKind>(principal.FindFirstValue(WorkspaceKind), out var kind)
            ? new WorkspaceInfo(
                kind,
                principal.FindFirstValue(WorkspaceName) ?? string.Empty,
                DateTimeOffset.TryParse(principal.FindFirstValue(WorkspaceExpires), CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out var expires) ? expires : null)
            : null;

    /// <summary>The signed-in person as the application layer knows them.</summary>
    public static CurrentUser ToCurrentUser(this ClaimsPrincipal principal)
    {
        var id = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The user is not signed in.");
        var name = principal.FindFirstValue(DisplayName) ?? principal.Identity?.Name ?? id;
        var role = Enum.TryParse<Role>(principal.FindFirstValue(ClaimTypes.Role), out var parsed) ? parsed : Role.Reporter;
        return new CurrentUser(id, name, role);
    }
}

public sealed record WorkspaceInfo(WorkspaceKind Kind, string Name, DateTimeOffset? ExpiresAt);
