using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Graphics;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class GraphicsLayerConfiguration : IEntityTypeConfiguration<GraphicsLayer>
{
    public void Configure(EntityTypeBuilder<GraphicsLayer> b)
    {
        b.ToTable("GraphicsLayers"); b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.Property(x => x.BusType).HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.State).HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.DataJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.LastError).HasMaxLength(4000);
        b.HasIndex(x => new { x.ChannelId, x.BusType, x.LayerNumber }).IsUnique();
        b.HasIndex(x => x.LoadedTemplateId); b.HasIndex(x => x.State);
        b.HasIndex(x => x.IsDeleted);
    }
}