using System.Text.Json;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Noviq.Rtg.Api.Health;

public static class HealthResponseWriter
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web)
        {
            WriteIndented = false
        };

    public static Task WriteAsync(
        HttpContext context,
        HealthReport report)
    {
        context.Response.ContentType =
            "application/json; charset=utf-8";

        var response = new
        {
            status = report.Status.ToString(),
            totalDurationMilliseconds =
                report.TotalDuration.TotalMilliseconds,
            checks = report.Entries
                .OrderBy(entry => entry.Key)
                .Select(
                    entry => new
                    {
                        name = entry.Key,
                        status = entry.Value.Status.ToString(),
                        description = entry.Value.Description,
                        durationMilliseconds =
                            entry.Value.Duration.TotalMilliseconds,
                        data = entry.Value.Data
                    })
        };

        return context.Response.WriteAsync(
            JsonSerializer.Serialize(
                response,
                JsonOptions));
    }
}
