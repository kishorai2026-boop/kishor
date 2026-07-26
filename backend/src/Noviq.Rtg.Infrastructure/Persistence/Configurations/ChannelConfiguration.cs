using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Channels;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class ChannelConfiguration : IEntityTypeConfiguration<Channel>
{
    public void Configure(EntityTypeBuilder<Channel> b)
    {
        b.ToTable("Channels"); b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.Property(x => x.Key).HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.Key).IsUnique();
        b.Property(x => x.Description).HasMaxLength(2000);
        b.HasIndex(x => x.AssignedRendererNodeId); b.HasIndex(x => x.IsEnabled);
        b.HasIndex(x => x.IsDeleted); b.Ignore(x => x.PrimaryOutput);
        b.Metadata.FindNavigation(nameof(Channel.OutputProfiles))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}