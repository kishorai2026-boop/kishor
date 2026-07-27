namespace Noviq.Rtg.Api.Middleware;
public sealed class CorrelationIdMiddleware
{
 public const string HeaderName="X-Correlation-ID"; private readonly RequestDelegate _next;
 public CorrelationIdMiddleware(RequestDelegate next)=>_next=next;
 public async Task InvokeAsync(HttpContext context)
 {
  var id=context.Request.Headers.TryGetValue(HeaderName,out var values)&&!string.IsNullOrWhiteSpace(values.FirstOrDefault())?values.First()!:Guid.NewGuid().ToString("N");
  context.TraceIdentifier=id; context.Response.Headers[HeaderName]=id; await _next(context);
 }
}
