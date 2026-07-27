using System.Diagnostics;
using System.Security.Claims;
using Serilog.Context;

namespace Noviq.Rtg.Api.Middleware;

public sealed class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(
        RequestDelegate next,
        ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(
        HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();

        var userId =
            context.User.FindFirstValue(
                ClaimTypes.NameIdentifier)
            ?? context.User.FindFirstValue("sub");

        var userName =
            context.User.FindFirstValue(
                ClaimTypes.Name)
            ?? context.User.Identity?.Name;

        using (LogContext.PushProperty(
                   "CorrelationId",
                   context.TraceIdentifier))
        using (LogContext.PushProperty(
                   "UserId",
                   userId ?? "anonymous"))
        using (LogContext.PushProperty(
                   "UserName",
                   userName ?? "anonymous"))
        {
            try
            {
                await _next(context);
            }
            finally
            {
                stopwatch.Stop();

                var level =
                    context.Response.StatusCode >= 500
                        ? LogLevel.Error
                        : context.Response.StatusCode >= 400
                            ? LogLevel.Warning
                            : LogLevel.Information;

                _logger.Log(
                    level,
                    "HTTP request completed. Method={Method} Path={Path} StatusCode={StatusCode} ElapsedMilliseconds={ElapsedMilliseconds} RemoteIp={RemoteIp} CorrelationId={CorrelationId}",
                    context.Request.Method,
                    context.Request.Path.Value,
                    context.Response.StatusCode,
                    stopwatch.Elapsed.TotalMilliseconds,
                    context.Connection.RemoteIpAddress?.ToString(),
                    context.TraceIdentifier);
            }
        }
    }
}
