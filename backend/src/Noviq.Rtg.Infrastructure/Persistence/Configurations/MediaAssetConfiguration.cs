using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Media;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class MediaAssetConfiguration : IEntityTypeConfiguration<MediaAsset>
{
    public void Configure(EntityTypeBuilder<MediaAsset> b)
    {
        b.ToTable("MediaAssets"); b.HasKey(x => x.Id);
        b.Property(x => x.FileName).HasMaxLength(255).IsRequired();
        b.Property(x => x.StorageKey).HasMaxLength(1000).IsRequired();
        b.HasIndex(x => x.StorageKey).IsUnique();
        b.Property(x => x.ContentType).HasMaxLength(255).IsRequired();
        b.Property(x => x.ChecksumSha256).HasMaxLength(64).IsFixedLength().IsRequired();
        b.HasIndex(x => x.ChecksumSha256);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.FailureReason).HasMaxLength(4000);
        b.HasIndex(x => x.Status); b.HasIndex(x => x.UploadedByUserId);
        b.HasIndex(x => x.IsDeleted);
    }
}