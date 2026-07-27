using Microsoft.EntityFrameworkCore;
using Noviq.Rtg.Application.Audit;
using Noviq.Rtg.Infrastructure.Persistence;
namespace Noviq.Rtg.Infrastructure.Audit;
public sealed class AuditQueryService : IAuditQueryService
{
 private const int MaxPageSize=200; private readonly RtgDbContext _db;
 public AuditQueryService(RtgDbContext db)=>_db=db;
 public async Task<PagedResult<AuditEventListItem>> GetAuditEventsAsync(int page,int pageSize,string? eventType,string? entityType,Guid? entityId,Guid? actorUserId,string? correlationId,DateTimeOffset? occurredFromUtc,DateTimeOffset? occurredToUtc,CancellationToken ct=default)
 {
  page=Math.Max(page,1); pageSize=Math.Clamp(pageSize,1,MaxPageSize); var q=_db.AuditEvents.AsNoTracking().AsQueryable();
  var et=eventType?.Trim().ToLowerInvariant(); if(!string.IsNullOrWhiteSpace(et))q=q.Where(x=>x.EventType==et);
  var ent=entityType?.Trim().ToLowerInvariant(); if(!string.IsNullOrWhiteSpace(ent))q=q.Where(x=>x.EntityType==ent);
  if(entityId.HasValue)q=q.Where(x=>x.EntityId==entityId.Value); if(actorUserId.HasValue)q=q.Where(x=>x.ActorUserId==actorUserId.Value);
  var cid=correlationId?.Trim(); if(!string.IsNullOrWhiteSpace(cid))q=q.Where(x=>x.CorrelationId==cid);
  if(occurredFromUtc.HasValue)q=q.Where(x=>x.OccurredAtUtc>=occurredFromUtc.Value); if(occurredToUtc.HasValue)q=q.Where(x=>x.OccurredAtUtc<=occurredToUtc.Value);
  var total=await q.CountAsync(ct); var items=await q.OrderByDescending(x=>x.OccurredAtUtc).ThenByDescending(x=>x.Id).Skip((page-1)*pageSize).Take(pageSize).Select(x=>new AuditEventListItem(x.Id,x.EventType,x.EntityType,x.EntityId,x.DataJson,x.OccurredAtUtc,x.ActorUserId,x.ActorName,x.CorrelationId,x.SourceIpAddress)).ToListAsync(ct);
  return new(items,page,pageSize,total);
 }
}
