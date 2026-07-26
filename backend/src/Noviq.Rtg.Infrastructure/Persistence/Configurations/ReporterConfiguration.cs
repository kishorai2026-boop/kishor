using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Media;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class ReporterConfiguration : IEntityTypeConfiguration<Reporter>
{
    public void Configure(EntityTypeBuilder<Reporter> b)
    {
        b.ToTable("Reporters"); b.HasKey(x => x.Id);
        b.Property(x => x.DisplayName).HasMaxLength(150).IsRequired();
        b.Property(x => x.Slug).HasMaxLength(150).IsRequired();
        b.HasIndex(x => x.Slug).IsUnique();
        b.Property(x => x.Designation).HasMaxLength(150);
        b.Property(x => x.Biography).HasMaxLength(5000);
        b.HasIndex(x => x.PortraitMediaAssetId);
        b.HasIndex(x => x.IsActive); b.HasIndex(x => x.IsDeleted);
    }
}