using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Channels;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class OutputProfileConfiguration : IEntityTypeConfiguration<OutputProfile>
{
    public void Configure(EntityTypeBuilder<OutputProfile> b)
    {
        b.ToTable("OutputProfiles"); b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.Property(x => x.OutputType).HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.ConfigurationJson).HasColumnType("nvarchar(max)").IsRequired();
        b.HasIndex(x => new { x.ChannelId, x.Name }).IsUnique();
        b.HasIndex(x => new { x.ChannelId, x.IsPrimary });
        b.HasIndex(x => x.IsDeleted);
        b.HasOne<Channel>().WithMany(nameof(Channel.OutputProfiles))
            .HasForeignKey(x => x.ChannelId).OnDelete(DeleteBehavior.Cascade);

        b.OwnsOne(x => x.VideoFormat, owned =>
        {
            owned.Property(x => x.Name).HasColumnName("VideoFormatName").HasMaxLength(100);
            owned.Property(x => x.Width).HasColumnName("VideoWidth");
            owned.Property(x => x.Height).HasColumnName("VideoHeight");
            owned.Property(x => x.FrameRateNumerator).HasColumnName("FrameRateNumerator");
            owned.Property(x => x.FrameRateDenominator).HasColumnName("FrameRateDenominator");
            owned.Property(x => x.Interlaced).HasColumnName("VideoInterlaced");
            owned.Property(x => x.DropFrame).HasColumnName("VideoDropFrame");
            owned.Ignore(x => x.FramesPerSecond);
        });
    }
}