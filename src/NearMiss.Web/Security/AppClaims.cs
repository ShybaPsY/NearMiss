using System.Security.Claims;
using NearMiss.Application.Users;

namespace NearMiss.Web.Security;

public static class AppClaims
{
    public const string DisplayName = "nearmiss:display_name";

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
