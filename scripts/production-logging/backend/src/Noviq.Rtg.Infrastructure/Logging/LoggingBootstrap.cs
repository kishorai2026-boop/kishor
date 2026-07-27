using System.Reflection;
using Microsoft.Extensions.Configuration;
using Serilog;
using Serilog.Events;

namespace Noviq.Rtg.Infrastructure.Logging;

public static class LoggingBootstrap
{
    public static LoggerConfiguration Create(
        IConfiguration configuration,
        string component,
        string environmentName)
    {
        return Configure(
            new LoggerConfiguration(),
            configuration,
            component,
            environmentName);
    }

    public static LoggerConfiguration Configure(
        LoggerConfiguration loggerConfiguration,
        IConfiguration configuration,
        string component,
        string environmentName)
    {
        ArgumentNullException.ThrowIfNull(loggerConfiguration);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(component);

        var filePath =
            LoggingPathResolver.Resolve(
                component,
                configuration);

        var retainedFileCount =
            configuration.GetValue<int?>(
                "Logging:RetainedFileCountLimit")
            ?? 31;

        var fileSizeLimit =
            configuration.GetValue<long?>(
                "Logging:FileSizeLimitBytes")
            ?? 52_428_800;

        var minimumLevelText =
            configuration["Logging:MinimumLevel"]
            ?? "Information";

        if (!Enum.TryParse<LogEventLevel>(
                minimumLevelText,
                ignoreCase: true,
                out var minimumLevel))
        {
            minimumLevel =
                LogEventLevel.Information;
        }

        var version =
            Assembly.GetEntryAssembly()?
                .GetName()
                .Version?
                .ToString()
            ?? "unknown";

        return loggerConfiguration
            .MinimumLevel.Is(minimumLevel)
            .MinimumLevel.Override(
                "Microsoft",
                LogEventLevel.Warning)
            .MinimumLevel.Override(
                "Microsoft.Hosting.Lifetime",
                LogEventLevel.Information)
            .MinimumLevel.Override(
                "Microsoft.EntityFrameworkCore.Database.Command",
                LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .Enrich.WithMachineName()
            .Enrich.WithProcessId()
            .Enrich.WithThreadId()
            .Enrich.WithProperty(
                "Application",
                "Noviq.Rtg")
            .Enrich.WithProperty(
                "Component",
                component)
            .Enrich.WithProperty(
                "Environment",
                environmentName)
            .Enrich.WithProperty(
                "Version",
                version)
            .WriteTo.Async(
                sink => sink.Console())
            .WriteTo.Async(
                sink => sink.File(
                    filePath,
                    rollingInterval:
                        RollingInterval.Day,
                    rollOnFileSizeLimit:
                        true,
                    fileSizeLimitBytes:
                        fileSizeLimit,
                    retainedFileCountLimit:
                        retainedFileCount,
                    shared:
                        true,
                    flushToDiskInterval:
                        TimeSpan.FromSeconds(1)));
    }
}
