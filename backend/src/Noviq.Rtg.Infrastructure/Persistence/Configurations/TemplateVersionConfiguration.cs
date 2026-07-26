using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Graphics;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class TemplateVersionConfiguration : IEntityTypeConfiguration<TemplateVersion>
{
    public void Configure(EntityTypeBuilder<TemplateVersion> b)
    {
        b.ToTable("TemplateVersions"); b.HasKey(x => x.Id);
        b.Property(x => x.Markup).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.SchemaJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.ChangeNote).HasMaxLength(1000);
        b.HasIndex(x => new { x.GraphicsTemplateId, x.VersionNumber }).IsUnique();
        b.HasIndex(x => x.IsPublished);
        b.HasOne<GraphicsTemplate>().WithMany(nameof(GraphicsTemplate.Versions))
            .HasForeignKey(x => x.GraphicsTemplateId).OnDelete(DeleteBehavior.Cascade);
    }
}