using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Rundowns;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class RundownItemConfiguration : IEntityTypeConfiguration<RundownItem>
{
    public void Configure(EntityTypeBuilder<RundownItem> b)
    {
        b.ToTable("RundownItems"); b.HasKey(x => x.Id);
        b.Property(x => x.Slug).HasMaxLength(200).IsRequired();
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.HasIndex(x => new { x.RundownId, x.Position }).IsUnique();
        b.HasIndex(x => x.NewsItemId); b.HasIndex(x => x.GraphicsTemplateId);
        b.HasIndex(x => x.IsDeleted);
        b.HasOne<Rundown>().WithMany(nameof(Rundown.Items))
            .HasForeignKey(x => x.RundownId).OnDelete(DeleteBehavior.Cascade);
    }
}