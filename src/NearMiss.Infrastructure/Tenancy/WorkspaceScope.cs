using Microsoft.AspNetCore.Http;

namespace NearMiss.Infrastructure.Tenancy;

/// <summary>
/// The workspace the current request works in: the signed-in person's, from their sign-in claim,
/// or one set explicitly by background work. Unknown means no workspace: queries then return
/// nothing and incident data cannot be saved.
/// </summary>
public sealed class WorkspaceScope(IHttpContextAccessor? http = null)
{
    public const string ClaimType = "nearmiss:workspace";

    private readonly IHttpContextAccessor? _http = http;
    private Guid? _explicit;

    public Guid? Current => _explicit
        ?? (Guid.TryParse(_http?.HttpContext?.User.FindFirst(ClaimType)?.Value, out var id) ? id : null);

    public static WorkspaceScope Of(Guid workspaceId)
    {
        var scope = new WorkspaceScope();
        scope.Use(workspaceId);
        return scope;
    }

    /// <summary>Works in the given workspace until the returned object is disposed.</summary>
    public IDisposable Use(Guid workspaceId)
    {
        var previous = _explicit;
        _explicit = workspaceId;
        return new Restore(this, previous);
    }

    private sealed class Restore(WorkspaceScope scope, Guid? previous) : IDisposable
    {
        public void Dispose() => scope._explicit = previous;
    }
}
