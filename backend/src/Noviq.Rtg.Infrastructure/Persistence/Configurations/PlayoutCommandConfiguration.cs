using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Playout;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class PlayoutCommandConfiguration : IEntityTypeConfiguration<PlayoutCommand>
{
    public void Configure(EntityTypeBuilder<PlayoutCommand> b)
    {
        b.ToTable("PlayoutCommands"); b.HasKey(x => x.Id);
        b.Property(x => x.CommandType).HasMaxLength(150).IsRequired();
        b.Property(x => x.PayloadJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.CorrelationId).HasMaxLength(150).IsRequired();
        b.HasIndex(x => x.CorrelationId).IsUnique();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.LastDispatchError).HasMaxLength(4000);
        b.HasIndex(x => x.Status); b.HasIndex(x => x.ChannelId);
        b.HasIndex(x => x.RendererNodeId); b.HasIndex(x => x.CreatedCommandAtUtc);
        b.HasIndex(x => x.IsDeleted);
    }
}