using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Playout;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class CommandAcknowledgementConfiguration : IEntityTypeConfiguration<CommandAcknowledgement>
{
    public void Configure(EntityTypeBuilder<CommandAcknowledgement> b)
    {
        b.ToTable("CommandAcknowledgements"); b.HasKey(x => x.Id);
        b.Property(x => x.CorrelationId).HasMaxLength(150).IsRequired();
        b.Property(x => x.Message).HasMaxLength(4000);
        b.HasIndex(x => x.PlayoutCommandId).IsUnique();
        b.HasIndex(x => x.CorrelationId); b.HasIndex(x => x.RendererNodeId);
        b.HasIndex(x => x.AcknowledgedAtUtc);
        b.HasOne<PlayoutCommand>().WithOne()
            .HasForeignKey<CommandAcknowledgement>(x => x.PlayoutCommandId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}