using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.News;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class NewsItemVersionConfiguration : IEntityTypeConfiguration<NewsItemVersion>
{
    public void Configure(EntityTypeBuilder<NewsItemVersion> b)
    {
        b.ToTable("NewsItemVersions"); b.HasKey(x => x.Id);
        b.Property(x => x.Headline).HasMaxLength(300).IsRequired();
        b.Property(x => x.Body).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.ChangeNote).HasMaxLength(1000);
        b.HasIndex(x => new { x.NewsItemId, x.VersionNumber }).IsUnique();
        b.HasOne<NewsItem>().WithMany(nameof(NewsItem.Versions))
            .HasForeignKey(x => x.NewsItemId).OnDelete(DeleteBehavior.Cascade);
    }
}