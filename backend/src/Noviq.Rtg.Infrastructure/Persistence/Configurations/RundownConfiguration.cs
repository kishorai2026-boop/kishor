using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Rundowns;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class RundownConfiguration : IEntityTypeConfiguration<Rundown>
{
    public void Configure(EntityTypeBuilder<Rundown> b)
    {
        b.ToTable("Rundowns"); b.HasKey(x => x.Id);
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.Description).HasMaxLength(2000);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
        b.HasIndex(x => x.ScheduledStartUtc); b.HasIndex(x => x.Status);
        b.HasIndex(x => x.IsDeleted);
        b.Ignore(x => x.TotalPlannedDuration);
        b.Metadata.FindNavigation(nameof(Rundown.Items))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}