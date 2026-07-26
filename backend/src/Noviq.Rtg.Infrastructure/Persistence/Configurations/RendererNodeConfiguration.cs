using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Playout;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class RendererNodeConfiguration : IEntityTypeConfiguration<RendererNode>
{
    public void Configure(EntityTypeBuilder<RendererNode> b)
    {
        b.ToTable("RendererNodes"); b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.Property(x => x.MachineName).HasMaxLength(255).IsRequired();
        b.Property(x => x.InstanceKey).HasMaxLength(200).IsRequired();
        b.HasIndex(x => x.InstanceKey).IsUnique();
        b.Property(x => x.CapabilitiesJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.LastError).HasMaxLength(4000);
        b.HasIndex(x => x.Status); b.HasIndex(x => x.LastHeartbeatUtc);
        b.HasIndex(x => x.IsEnabled); b.HasIndex(x => x.IsDeleted);
    }
}