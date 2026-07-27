using System.Security.Claims;
using Microsoft.AspNetCore.Http;
namespace Noviq.Rtg.Infrastructure.Audit;
public sealed class HttpRequestAuditContext : IRequestAuditContext
{
 private readonly IHttpContextAccessor _accessor;
 public HttpRequestAuditContext(IHttpContextAccessor accessor)=>_accessor=accessor;
 public Guid? ActorUserId { get { var p=_accessor.HttpContext?.User; var v=p?.FindFirstValue(ClaimTypes.NameIdentifier)??p?.FindFirstValue("sub"); return Guid.TryParse(v,out var id)?id:null; } }
 public string? ActorName => _accessor.HttpContext?.User.FindFirstValue(ClaimTypes.Name) ?? _accessor.HttpContext?.User.Identity?.Name;
 public string CorrelationId => _accessor.HttpContext?.TraceIdentifier ?? Guid.NewGuid().ToString("N");
 public string? SourceIpAddress => _accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
}
