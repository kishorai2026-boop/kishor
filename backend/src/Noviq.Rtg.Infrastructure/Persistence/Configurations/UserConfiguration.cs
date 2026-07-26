using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Users;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("Users"); b.HasKey(x => x.Id);
        b.Property(x => x.UserName).HasMaxLength(100).IsRequired();
        b.Property(x => x.NormalizedUserName).HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.NormalizedUserName).IsUnique();
        b.Property(x => x.DisplayName).HasMaxLength(150).IsRequired();
        b.Property(x => x.Email).HasMaxLength(254); b.HasIndex(x => x.Email);
        b.Property(x => x.PasswordHash).HasMaxLength(1000).IsRequired();
        b.Property(x => x.SecurityStamp).HasMaxLength(64).IsRequired();
        b.HasIndex(x => x.IsActive); b.HasIndex(x => x.IsDeleted);
        b.Metadata.FindNavigation(nameof(User.UserRoles))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}