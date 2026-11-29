using Microsoft.AspNetCore.Identity;
using NearMiss.Application.Users;
using NearMiss.Infrastructure.Tenancy;

namespace NearMiss.Infrastructure.Identity;

/// <summary>
/// A login. Each person has exactly one role, kept in a column and issued as a role claim
/// at sign-in, which keeps the queries simpler than ASP.NET Identity's role tables.
/// </summary>
public sealed class AppUser : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;

    public Role Role { get; set; }

    /// <summary>People who left keep their history but can no longer sign in or be assigned.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>The workspace this person belongs to; they see and change nothing outside it.</summary>
    public Guid WorkspaceId { get; set; }

    /// <summary>When the person accepted the demo terms on registering (demo only).</summary>
    public DateTimeOffset? TermsAcceptedAt { get; set; }
}
