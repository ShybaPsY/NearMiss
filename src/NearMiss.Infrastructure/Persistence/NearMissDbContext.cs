using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NearMiss.Domain;
using NearMiss.Infrastructure.Identity;
using NearMiss.Infrastructure.Tenancy;

namespace NearMiss.Infrastructure.Persistence;

public sealed class NearMissDbContext(DbContextOptions<NearMissDbContext> options, WorkspaceScope workspace)
    : IdentityUserContext<AppUser>(options), IDataProtectionKeyContext
{
    internal const string WorkspaceColumn = "WorkspaceId";

    private readonly WorkspaceScope _workspace = workspace;

    public DbSet<Workspace> Workspaces => Set<Workspace>();

    /// <summary>Keys that protect sign-in cookies; kept in the database so a restart keeps people signed in.</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    public DbSet<Incident> Incidents => Set<Incident>();

    public DbSet<CorrectiveAction> CorrectiveActions => Set<CorrectiveAction>();

    public DbSet<IncidentEvent> IncidentEvents => Set<IncidentEvent>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(NearMissDbContext).Assembly);

        // Incident data belongs to a workspace through a column the domain never sees.
        builder.Entity<Incident>().Property<Guid>(WorkspaceColumn);
        builder.Entity<Incident>().HasIndex(WorkspaceColumn);
        builder.Entity<Incident>().HasOne<Workspace>().WithMany().HasForeignKey(WorkspaceColumn).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<CorrectiveAction>().Property<Guid>(WorkspaceColumn);
        builder.Entity<CorrectiveAction>().HasIndex(WorkspaceColumn);
        builder.Entity<IncidentEvent>().Property<Guid>(WorkspaceColumn);
        builder.Entity<IncidentEvent>().HasIndex(WorkspaceColumn);
    }
}
