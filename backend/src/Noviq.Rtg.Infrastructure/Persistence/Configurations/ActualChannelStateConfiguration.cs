using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Playout;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class ActualChannelStateConfiguration : IEntityTypeConfiguration<ActualChannelState>
{
    public void Configure(EntityTypeBuilder<ActualChannelState> b)
    {
        b.ToTable("ActualChannelStates"); b.HasKey(x => x.Id);
        b.Property(x => x.StateJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.Revision).IsConcurrencyToken();
        b.HasIndex(x => x.ChannelId).IsUnique();
        b.HasIndex(x => x.RendererNodeId); b.HasIndex(x => x.ReportedAtUtc);
        b.HasIndex(x => x.IsDeleted);
    }
}