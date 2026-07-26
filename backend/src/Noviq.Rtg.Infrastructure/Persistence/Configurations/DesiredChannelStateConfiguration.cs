using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Playout;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class DesiredChannelStateConfiguration : IEntityTypeConfiguration<DesiredChannelState>
{
    public void Configure(EntityTypeBuilder<DesiredChannelState> b)
    {
        b.ToTable("DesiredChannelStates"); b.HasKey(x => x.Id);
        b.Property(x => x.StateJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.Revision).IsConcurrencyToken();
        b.HasIndex(x => x.ChannelId).IsUnique();
        b.HasIndex(x => x.IsDeleted);
    }
}