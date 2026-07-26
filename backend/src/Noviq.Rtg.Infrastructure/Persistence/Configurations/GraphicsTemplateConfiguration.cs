using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Graphics;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class GraphicsTemplateConfiguration : IEntityTypeConfiguration<GraphicsTemplate>
{
    public void Configure(EntityTypeBuilder<GraphicsTemplate> b)
    {
        b.ToTable("GraphicsTemplates"); b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.EngineKey).HasMaxLength(150).IsRequired();
        b.HasIndex(x => x.EngineKey).IsUnique();
        b.Property(x => x.Description).HasMaxLength(2000);
        b.HasIndex(x => x.IsActive); b.HasIndex(x => x.IsDeleted);
        b.Ignore(x => x.CurrentVersion); b.Ignore(x => x.PublishedVersion);
        b.Metadata.FindNavigation(nameof(GraphicsTemplate.Versions))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}