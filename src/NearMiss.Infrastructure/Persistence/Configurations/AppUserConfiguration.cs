using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NearMiss.Domain;
using NearMiss.Infrastructure.Identity;

namespace NearMiss.Infrastructure.Persistence.Configurations;

internal sealed class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.Property(u => u.DisplayName).HasMaxLength(Limits.PersonName);
        builder.Property(u => u.Role).HasConversion<string>().HasMaxLength(32);
    }
}
