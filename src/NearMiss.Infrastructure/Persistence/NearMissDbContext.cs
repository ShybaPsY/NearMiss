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

    private static readonly Type[] WorkspaceData = [typeof(Incident), typeof(CorrectiveAction), typeof(IncidentEvent)];

    private readonly WorkspaceScope _workspace = workspace;

    /// <summary>The workspace every query is limited to; without one, the empty id matches no row.</summary>
    internal Guid WorkspaceFilter => _workspace.Current ?? Guid.Empty;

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

        // Every query of incident data sees only the current workspace, whoever writes the query.
        builder.Entity<Incident>().HasQueryFilter(i => EF.Property<Guid>(i, WorkspaceColumn) == WorkspaceFilter);
        builder.Entity<CorrectiveAction>().HasQueryFilter(a => EF.Property<Guid>(a, WorkspaceColumn) == WorkspaceFilter);
        builder.Entity<IncidentEvent>().HasQueryFilter(e => EF.Property<Guid>(e, WorkspaceColumn) == WorkspaceFilter);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        StampWorkspace();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        StampWorkspace();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>New incidents, actions and history entries go into the current workspace, or are refused.</summary>
    private void StampWorkspace()
    {
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.State != EntityState.Added || !WorkspaceData.Contains(entry.Metadata.ClrType))
            {
                continue;
            }

            var column = entry.Property(WorkspaceColumn);
            if (column.CurrentValue is Guid id && id != Guid.Empty)
            {
                continue;
            }

            column.CurrentValue = _workspace.Current
                ?? throw new InvalidOperationException("Incident data can only be saved inside a workspace.");
        }
    }
}
