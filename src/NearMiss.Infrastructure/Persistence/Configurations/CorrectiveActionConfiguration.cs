using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NearMiss.Domain;

namespace NearMiss.Infrastructure.Persistence.Configurations;

internal sealed class CorrectiveActionConfiguration : IEntityTypeConfiguration<CorrectiveAction>
{
    public void Configure(EntityTypeBuilder<CorrectiveAction> builder)
    {
        builder.ToTable("CorrectiveActions");
        builder.HasKey(a => a.Id);
        // The domain creates the id; without this EF would take a new action for an existing row.
        builder.Property(a => a.Id).ValueGeneratedNever();

        builder.Property(a => a.Description).HasMaxLength(Limits.ActionDescription);
        builder.Property(a => a.AssigneeId).HasMaxLength(450);
        builder.Property(a => a.AssigneeName).HasMaxLength(Limits.PersonName);
        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(a => a.CompletionNotes).HasMaxLength(Limits.Notes);
        builder.Property(a => a.CancellationReason).HasMaxLength(Limits.Notes);

        builder.HasIndex(a => new { a.IncidentId, a.Number }).IsUnique();
        builder.HasIndex(a => new { a.AssigneeId, a.Status });
    }
}
