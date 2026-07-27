namespace Noviq.Rtg.Infrastructure.Audit;
public interface IRequestAuditContext
{
 Guid? ActorUserId { get; }
 string? ActorName { get; }
 string CorrelationId { get; }
 string? SourceIpAddress { get; }
}
