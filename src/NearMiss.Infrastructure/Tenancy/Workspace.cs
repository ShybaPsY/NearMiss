namespace NearMiss.Infrastructure.Tenancy;

public enum WorkspaceKind
{
    /// <summary>A real installation's own data.</summary>
    Organization,

    /// <summary>The demo's shared space with the one-click sample accounts.</summary>
    Sample,

    /// <summary>A demo visitor's own test space, deleted when it expires.</summary>
    Private,
}

/// <summary>
/// A separate set of people and incidents. Nothing in one workspace can be seen or changed
/// from another; the database filters every query by the signed-in person's workspace.
/// </summary>
public sealed class Workspace
{
    /// <summary>The workspace of a real installation; created by the migrations.</summary>
    public static readonly Guid DefaultId = new("6f1d4c3a-0000-4000-8000-000000000001");

    /// <summary>The demo's shared sample workspace.</summary>
    public static readonly Guid SampleId = new("6f1d4c3a-0000-4000-8000-000000000002");

    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public WorkspaceKind Kind { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>When a private test space is deleted with everything in it.</summary>
    public DateTimeOffset? ExpiresAt { get; set; }
}
