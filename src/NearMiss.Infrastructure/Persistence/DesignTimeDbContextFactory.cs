using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using NearMiss.Infrastructure.Tenancy;

namespace NearMiss.Infrastructure.Persistence;

/// <summary>Lets <c>dotnet ef migrations add</c> build the model without starting the web app.</summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<NearMissDbContext>
{
    public NearMissDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<NearMissDbContext>()
            .UseNpgsql("Host=localhost;Database=nearmiss_design")
            .Options,
            new WorkspaceScope());
}
