namespace Noviq.Rtg.Application.Audit;
public interface IAuditQueryService
{
 Task<PagedResult<AuditEventListItem>> GetAuditEventsAsync(int page,int pageSize,string? eventType,string? entityType,Guid? entityId,Guid? actorUserId,string? correlationId,DateTimeOffset? occurredFromUtc,DateTimeOffset? occurredToUtc,CancellationToken cancellationToken=default);
}
