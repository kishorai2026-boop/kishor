using Microsoft.Extensions.DependencyInjection;
using Noviq.Rtg.Application.Audit;
using Noviq.Rtg.Infrastructure.Persistence.Interceptors;
namespace Noviq.Rtg.Infrastructure.Audit;
public static class AuditRuntimeExtensions
{
 public static IServiceCollection AddAuditRuntime(this IServiceCollection services)
 {
  ArgumentNullException.ThrowIfNull(services);
  services.AddHttpContextAccessor();
  services.AddScoped<IRequestAuditContext,HttpRequestAuditContext>();
  services.AddScoped<AuditableEntityInterceptor>();
  services.AddScoped<IAuditQueryService,AuditQueryService>();
  return services;
 }
}
