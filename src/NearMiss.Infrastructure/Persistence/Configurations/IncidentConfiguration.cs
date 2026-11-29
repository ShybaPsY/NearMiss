using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NearMiss.Domain;

namespace NearMiss.Infrastructure.Persistence.Configurations;

internal sealed class IncidentConfiguration : IEntityTypeConfiguration<Incident>
{
    public void Configure(EntityTypeBuilder<Incident> builder)
    {
        builder.ToTable("Incidents");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).UseIdentityAlwaysColumn();

        builder.Property(i => i.Title).HasMaxLength(Limits.Title);
        builder.Property(i => i.Description).HasMaxLength(Limits.Description);
        builder.Property(i => i.Location).HasMaxLength(Limits.Location);
        builder.Property(i => i.Type).HasConversion<string>().HasMaxLength(32);
        builder.Property(i => i.Status).HasConversion<string>().HasMaxLength(32);
        // Severity stays numeric so "most severe first" sorts correctly in SQL.
        builder.Property(i => i.Severity).HasConversion<short>();
        builder.Property(i => i.ReportedById).HasMaxLength(450);
        builder.Property(i => i.ReportedByName).HasMaxLength(Limits.PersonName);
        builder.Property(i => i.InvestigatorId).HasMaxLength(450);
        builder.Property(i => i.InvestigatorName).HasMaxLength(Limits.PersonName);
        builder.Property(i => i.RootCause).HasMaxLength(Limits.RootCause);
        builder.Property(i => i.ClosingSummary).HasMaxLength(Limits.Summary);

        // PostgreSQL's xmin changes on every update of the row; every domain change touches
        // UpdatedAt, so two people saving the same incident at once cannot overwrite each other.
        builder.Property<uint>("Version").IsRowVersion();

        builder.HasMany(i => i.Actions).WithOne().HasForeignKey(a => a.IncidentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(i => i.History).WithOne().HasForeignKey("IncidentId").OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(i => i.Actions).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(i => i.History).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(i => i.Status);
        builder.HasIndex(i => i.ReportedById);
        builder.HasIndex(i => i.OccurredAt);
    }
}
