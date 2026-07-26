using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.News;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class NewsItemConfiguration : IEntityTypeConfiguration<NewsItem>
{
    public void Configure(EntityTypeBuilder<NewsItem> b)
    {
        b.ToTable("NewsItems"); b.HasKey(x => x.Id);
        b.Property(x => x.Slug).HasMaxLength(200).IsRequired();
        b.HasIndex(x => x.Slug).IsUnique();
        b.Property(x => x.Priority).HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
        b.HasIndex(x => x.Status); b.HasIndex(x => x.Priority);
        b.HasIndex(x => x.AuthorUserId); b.HasIndex(x => x.AssignedEditorUserId);
        b.HasIndex(x => x.IsDeleted);
        b.Ignore(x => x.CurrentVersion);
        b.Metadata.FindNavigation(nameof(NewsItem.Versions))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}