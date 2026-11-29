using NearMiss.Application.Users;
using NearMiss.Testing;
using Reqnroll;

namespace NearMiss.Specs.Steps;

[Binding]
public sealed class Transformations
{
    /// <summary>Lets steps name people ("Sam Supervisor") instead of ids.</summary>
    [StepArgumentTransformation]
    public static CurrentUser ToUser(string name) => SignedIn.All.Single(u => u.Name == name);
}
