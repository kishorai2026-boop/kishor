using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Audit;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class AuditEventConfiguration : IEntityTypeConfiguration<AuditEvent>
{
    public void Configure(EntityTypeBuilder<AuditEvent> b)
    {
        b.ToTable("AuditEvents"); b.HasKey(x => x.Id);
        b.Property(x => x.EventType).HasMaxLength(150).IsRequired();
        b.Property(x => x.EntityType).HasMaxLength(150).IsRequired();
        b.Property(x => x.DataJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.ActorName).HasMaxLength(250);
        b.Property(x => x.CorrelationId).HasMaxLength(150).IsRequired();
        b.Property(x => x.SourceIpAddress).HasMaxLength(64);
        b.HasIndex(x => x.CorrelationId); b.HasIndex(x => x.OccurredAtUtc);
        b.HasIndex(x => x.ActorUserId);
        b.HasIndex(x => new { x.EntityType, x.EntityId });
    }
}