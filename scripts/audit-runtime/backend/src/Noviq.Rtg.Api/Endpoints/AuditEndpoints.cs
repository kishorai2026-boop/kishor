using Noviq.Rtg.Application.Audit;
using Noviq.Rtg.Infrastructure.Authorization;
namespace Noviq.Rtg.Api.Endpoints;
public static class AuditEndpoints
{
 public static IEndpointRouteBuilder MapAuditEndpoints(this IEndpointRouteBuilder endpoints)
 {
  endpoints.MapGet("/api/audit-events",GetAsync).WithTags("Audit").RequireAuthorization(PermissionPolicy.For("audit.read")); return endpoints;
 }
 private static async Task<IResult> GetAsync(IAuditQueryService service,int page=1,int pageSize=50,string? eventType=null,string? entityType=null,Guid? entityId=null,Guid? actorUserId=null,string? correlationId=null,DateTimeOffset? occurredFromUtc=null,DateTimeOffset? occurredToUtc=null,CancellationToken cancellationToken=default)
  => Results.Ok(await service.GetAuditEventsAsync(page,pageSize,eventType,entityType,entityId,actorUserId,correlationId,occurredFromUtc,occurredToUtc,cancellationToken));
}
