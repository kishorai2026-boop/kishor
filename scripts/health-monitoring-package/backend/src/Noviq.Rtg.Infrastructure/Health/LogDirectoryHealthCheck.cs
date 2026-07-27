using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Noviq.Rtg.Infrastructure.Health;

public sealed class LogDirectoryHealthCheck(
    IConfiguration configuration)
    : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            var configuredPath =
                configuration["Logging:FilePath"];

            var directory = ResolveDirectory(
                configuredPath);

            Directory.CreateDirectory(directory);

            var probePath = Path.Combine(
                directory,
                $".noviq-health-{Guid.NewGuid():N}.tmp");

            File.WriteAllText(
                probePath,
                DateTimeOffset.UtcNow.ToString("O"));

            File.Delete(probePath);

            return Task.FromResult(
                HealthCheckResult.Healthy(
                    "The logging directory is writable.",
                    new Dictionary<string, object>
                    {
                        ["path"] = directory
                    }));
        }
        catch (Exception exception)
        {
            return Task.FromResult(
                HealthCheckResult.Unhealthy(
                    "The logging directory is not writable.",
                    exception));
        }
    }

    private static string ResolveDirectory(
        string? configuredPath)
    {
        if (!string.IsNullOrWhiteSpace(configuredPath))
        {
            var expanded =
                Environment.ExpandEnvironmentVariables(
                    configuredPath);

            if (Path.HasExtension(expanded))
            {
                return Path.GetDirectoryName(
                           Path.GetFullPath(expanded))
                       ?? AppContext.BaseDirectory;
            }

            return Path.GetFullPath(expanded);
        }

        var localApplicationData =
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData);

        if (string.IsNullOrWhiteSpace(localApplicationData))
        {
            localApplicationData =
                AppContext.BaseDirectory;
        }

        return Path.Combine(
            localApplicationData,
            "NOVIQ",
            "NoviqRtg",
            "Logs");
    }
}
