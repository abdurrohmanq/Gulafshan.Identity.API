using Gulafshan.Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gulafshan.Identity.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(u => u.FullName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(u => u.RefreshTokenHash)
            .HasMaxLength(512);

        builder.HasIndex(u => u.Email).IsUnique();
        builder.HasIndex(u => u.RefreshTokenHash);
        builder.HasIndex(u => u.CreatedAtUtc);
    }
}
