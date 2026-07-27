using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Noviq.Rtg.Api.Endpoints;

public static class SystemEndpoints
{
    private static readonly DateTimeOffset StartedAtUtc =
        Process.GetCurrentProcess()
            .StartTime
            .ToUniversalTime();

    public static IEndpointRouteBuilder MapSystemEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var group = endpoints.MapGroup(
            "/api/system");

        group.MapGet(
            "/info",
            (IHostEnvironment environment) =>
                Results.Ok(
                    CreateSystemInfo(environment)));

        group.MapGet(
            "/diagnostics",
            async (
                HealthCheckService healthChecks,
                IHostEnvironment environment,
                CancellationToken cancellationToken) =>
            {
                var report = await healthChecks.CheckHealthAsync(
                    cancellationToken);

                return Results.Ok(
                    new
                    {
                        system = CreateSystemInfo(environment),
                        health = new
                        {
                            status = report.Status.ToString(),
                            checks = report.Entries
                                .OrderBy(entry => entry.Key)
                                .Select(
                                    entry => new
                                    {
                                        name = entry.Key,
                                        status =
                                            entry.Value.Status.ToString(),
                                        description =
                                            entry.Value.Description,
                                        durationMilliseconds =
                                            entry.Value.Duration
                                                .TotalMilliseconds
                                    })
                        },
                        process = new
                        {
                            uptimeSeconds =
                                (DateTimeOffset.UtcNow - StartedAtUtc)
                                    .TotalSeconds,
                            workingSetBytes =
                                Environment.WorkingSet,
                            processorCount =
                                Environment.ProcessorCount
                        }
                    });
            })
            .RequireAuthorization();

        return endpoints;
    }

    private static object CreateSystemInfo(
        IHostEnvironment environment)
    {
        var assembly =
            Assembly.GetEntryAssembly()
            ?? typeof(SystemEndpoints).Assembly;

        var version =
            assembly.GetCustomAttribute<
                AssemblyInformationalVersionAttribute>()
                ?.InformationalVersion
            ?? assembly.GetName().Version?.ToString()
            ?? "unknown";

        return new
        {
            application = environment.ApplicationName,
            version,
            environment = environment.EnvironmentName,
            framework = RuntimeInformation.FrameworkDescription,
            operatingSystem =
                RuntimeInformation.OSDescription,
            processArchitecture =
                RuntimeInformation.ProcessArchitecture.ToString(),
            startedAtUtc = StartedAtUtc
        };
    }
}
