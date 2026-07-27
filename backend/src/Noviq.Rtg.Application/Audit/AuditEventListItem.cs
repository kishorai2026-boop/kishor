namespace Noviq.Rtg.Application.Audit;
public sealed record AuditEventListItem(Guid Id,string EventType,string EntityType,Guid? EntityId,string DataJson,DateTimeOffset OccurredAtUtc,Guid? ActorUserId,string? ActorName,string CorrelationId,string? SourceIpAddress);
