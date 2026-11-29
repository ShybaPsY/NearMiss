using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NearMiss.Domain;
using NearMiss.Infrastructure.Identity;

namespace NearMiss.Infrastructure.Persistence;

public sealed class NearMissDbContext(DbContextOptions<NearMissDbContext> options)
    : IdentityUserContext<AppUser>(options)
{
    public DbSet<Incident> Incidents => Set<Incident>();

    public DbSet<CorrectiveAction> CorrectiveActions => Set<CorrectiveAction>();

    public DbSet<IncidentEvent> IncidentEvents => Set<IncidentEvent>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(NearMissDbContext).Assembly);
    }
}
