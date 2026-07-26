$ErrorActionPreference = "Stop"

$repoRoot = [System.IO.Path]::GetFullPath(
    (Join-Path $PSScriptRoot "..")
)

$infrastructureRoot = Join-Path `
    $repoRoot `
    "backend\src\Noviq.Rtg.Infrastructure"

$apiRoot = Join-Path `
    $repoRoot `
    "backend\src\Noviq.Rtg.Api"

function Write-Utf8SourceFile {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Path,

        [Parameter(Mandatory = $true)]
        [string]$Content
    )

    $directory = Split-Path $Path -Parent

    New-Item `
        -ItemType Directory `
        -Path $directory `
        -Force | Out-Null

    [System.IO.File]::WriteAllText(
        $Path,
        $Content.TrimStart(),
        [System.Text.UTF8Encoding]::new($false)
    )

    Write-Host "Created: $Path"
}

Write-Utf8SourceFile `
    (Join-Path $infrastructureRoot "Persistence\DatabaseOptions.cs") @'
namespace Noviq.Rtg.Infrastructure.Persistence;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    public bool ApplyMigrationsOnStartup { get; init; }

    public int CommandTimeoutSeconds { get; init; } = 30;

    public int MaxRetryCount { get; init; } = 5;

    public int MaxRetryDelaySeconds { get; init; } = 10;

    public bool EnableDetailedErrors { get; init; }

    public bool EnableSensitiveDataLogging { get; init; }
}
'@

Write-Utf8SourceFile `
    (Join-Path $infrastructureRoot "Persistence\DatabaseStartupExtensions.cs") @'
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Noviq.Rtg.Infrastructure.Persistence;

public static class DatabaseStartupExtensions
{
    public static async Task ApplyDatabaseStartupTasksAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);

        await using var scope =
            services.CreateAsyncScope();

        var scopedServices = scope.ServiceProvider;

        var options = scopedServices
            .GetRequiredService<IOptions<DatabaseOptions>>()
            .Value;

        var logger = scopedServices
            .GetRequiredService<
                ILoggerFactory>()
            .CreateLogger(
                "Noviq.Rtg.DatabaseStartup");

        if (!options.ApplyMigrationsOnStartup)
        {
            logger.LogInformation(
                "Automatic database migration is disabled.");

            return;
        }

        logger.LogInformation(
            "Automatic database migration is enabled.");

        try
        {
            var initializer =
                scopedServices.GetRequiredService<DbInitializer>();

            await initializer.InitializeAsync(
                cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(
                "Database startup tasks were cancelled.");

            throw;
        }
        catch (Exception exception)
        {
            logger.LogCritical(
                exception,
                "Database startup tasks failed.");

            throw;
        }
    }
}
'@

Write-Utf8SourceFile `
    (Join-Path $infrastructureRoot "Persistence\RtgDatabaseHealthCheck.cs") @'
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Noviq.Rtg.Infrastructure.Persistence;

public sealed class RtgDatabaseHealthCheck
    : IHealthCheck
{
    private readonly RtgDbContext _dbContext;

    public RtgDatabaseHealthCheck(
        RtgDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var canConnect =
                await _dbContext.Database.CanConnectAsync(
                    cancellationToken);

            return canConnect
                ? HealthCheckResult.Healthy(
                    "RTG database connection succeeded.")
                : HealthCheckResult.Unhealthy(
                    "RTG database connection failed.");
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy(
                "RTG database health check failed.",
                exception);
        }
    }
}
'@

Write-Utf8SourceFile `
    (Join-Path $infrastructureRoot "DependencyInjection.cs") @'
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Noviq.Rtg.Infrastructure.Persistence;

namespace Noviq.Rtg.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<DatabaseOptions>()
            .Bind(
                configuration.GetSection(
                    DatabaseOptions.SectionName))
            .Validate(
                options =>
                    options.CommandTimeoutSeconds > 0,
                "Database command timeout must be greater than zero.")
            .Validate(
                options =>
                    options.MaxRetryCount >= 0,
                "Database retry count cannot be negative.")
            .Validate(
                options =>
                    options.MaxRetryDelaySeconds > 0,
                "Database retry delay must be greater than zero.")
            .ValidateOnStart();

        var connectionString =
            configuration.GetConnectionString(
                "RtgDatabase");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'RtgDatabase' was not configured.");
        }

        services.AddDbContext<RtgDbContext>(
            (serviceProvider, dbContextOptions) =>
            {
                var databaseOptions = serviceProvider
                    .GetRequiredService<
                        IOptions<DatabaseOptions>>()
                    .Value;

                dbContextOptions.UseSqlServer(
                    connectionString,
                    sqlServerOptions =>
                    {
                        sqlServerOptions.MigrationsAssembly(
                            typeof(RtgDbContext)
                                .Assembly
                                .FullName);

                        sqlServerOptions.CommandTimeout(
                            databaseOptions
                                .CommandTimeoutSeconds);

                        sqlServerOptions.EnableRetryOnFailure(
                            maxRetryCount:
                                databaseOptions.MaxRetryCount,
                            maxRetryDelay:
                                TimeSpan.FromSeconds(
                                    databaseOptions
                                        .MaxRetryDelaySeconds),
                            errorNumbersToAdd: null);
                    });

                if (databaseOptions.EnableDetailedErrors)
                {
                    dbContextOptions.EnableDetailedErrors();
                }

                if (databaseOptions
                    .EnableSensitiveDataLogging)
                {
                    dbContextOptions
                        .EnableSensitiveDataLogging();
                }
            });

        services.AddScoped<DbInitializer>();

        services
            .AddHealthChecks()
            .AddCheck<RtgDatabaseHealthCheck>(
                "rtg-database",
                tags:
                [
                    "database",
                    "ready"
                ]);

        return services;
    }
}
'@

Write-Utf8SourceFile `
    (Join-Path $apiRoot "Program.cs") @'
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Noviq.Rtg.Infrastructure;
using Noviq.Rtg.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddInfrastructure(
    builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

await app.Services.ApplyDatabaseStartupTasksAsync(
    app.Lifetime.ApplicationStopping);

app.MapGet(
    "/",
    () => Results.Ok(
        new
        {
            service = "Noviq RTG API",
            status = "running"
        }));

app.MapHealthChecks(
    "/health/live",
    new HealthCheckOptions
    {
        Predicate = _ => false
    });

app.MapHealthChecks(
    "/health/ready",
    new HealthCheckOptions
    {
        Predicate = registration =>
            registration.Tags.Contains("ready")
    });

app.MapHealthChecks(
    "/health/database",
    new HealthCheckOptions
    {
        Predicate = registration =>
            registration.Tags.Contains("database")
    });

app.Run();
'@

Write-Utf8SourceFile `
    (Join-Path $apiRoot "appsettings.json") @'
{
  "ConnectionStrings": {
    "RtgDatabase": ""
  },
  "Database": {
    "ApplyMigrationsOnStartup": false,
    "CommandTimeoutSeconds": 30,
    "MaxRetryCount": 5,
    "MaxRetryDelaySeconds": 10,
    "EnableDetailedErrors": false,
    "EnableSensitiveDataLogging": false
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore.Database.Command": "Warning"
    }
  },
  "AllowedHosts": "*"
}
'@

Write-Utf8SourceFile `
    (Join-Path $apiRoot "appsettings.Development.json") @'
{
  "ConnectionStrings": {
    "RtgDatabase": "Server=(localdb)\\MSSQLLocalDB;Database=NoviqRtg;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
  },
  "Database": {
    "ApplyMigrationsOnStartup": true,
    "CommandTimeoutSeconds": 60,
    "MaxRetryCount": 5,
    "MaxRetryDelaySeconds": 10,
    "EnableDetailedErrors": true,
    "EnableSensitiveDataLogging": false
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Information",
      "Microsoft.EntityFrameworkCore.Database.Command": "Information"
    }
  }
}
'@

Write-Host ""
Write-Host "Database runtime integration files created successfully."
Write-Host "Repository: $repoRoot"
