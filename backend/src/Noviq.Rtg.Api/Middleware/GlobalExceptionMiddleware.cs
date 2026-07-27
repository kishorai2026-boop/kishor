using System.Diagnostics;
using System.Text.Json;

namespace Noviq.Rtg.Api.Middleware;

public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(
        HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException)
            when (context.RequestAborted.IsCancellationRequested)
        {
            _logger.LogWarning(
                "Request was cancelled. Method={Method} Path={Path} CorrelationId={CorrelationId}",
                context.Request.Method,
                context.Request.Path,
                context.TraceIdentifier);

            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Unhandled request exception. Method={Method} Path={Path} CorrelationId={CorrelationId} TraceId={TraceId}",
                context.Request.Method,
                context.Request.Path,
                context.TraceIdentifier,
                Activity.Current?.TraceId.ToString());

            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.StatusCode =
                StatusCodes.Status500InternalServerError;

            context.Response.ContentType =
                "application/problem+json";

            var payload = new
            {
                type = "https://httpstatuses.com/500",
                title = "An unexpected error occurred.",
                status = 500,
                correlationId = context.TraceIdentifier
            };

            await JsonSerializer.SerializeAsync(
                context.Response.Body,
                payload,
                cancellationToken:
                    context.RequestAborted);
        }
    }
}
