using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NearMiss.Domain;
using NearMiss.Infrastructure.Identity;

namespace NearMiss.Infrastructure.Persistence;

public sealed class NearMissDbContext(DbContextOptions<NearMissDbContext> options)
    : IdentityUserContext<AppUser>(options), IDataProtectionKeyContext
{
    /// <summary>Keys that protect sign-in cookies; kept in the database so a restart keeps people signed in.</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    public DbSet<Incident> Incidents => Set<Incident>();

    public DbSet<CorrectiveAction> CorrectiveActions => Set<CorrectiveAction>();

    public DbSet<IncidentEvent> IncidentEvents => Set<IncidentEvent>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(NearMissDbContext).Assembly);
    }
}
