using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Noviq.Rtg.Infrastructure.Health;
using Noviq.Rtg.Infrastructure.Persistence;
using Noviq.Rtg.Infrastructure.Persistence.Interceptors;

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
                dbContextOptions.AddInterceptors(
                    serviceProvider.GetRequiredService<
                        AuditableEntityInterceptor>());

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
            .AddOptions<SecuritySeedOptions>()
            .Bind(
                configuration.GetSection(
                    SecuritySeedOptions.SectionName));

        services.AddScoped<SecuritySeeder>();

        services
            .AddHealthChecks()
            .AddCheck<RtgDatabaseHealthCheck>(
                "rtg-database",
                tags:
                [
                    "database",
                    "ready"
                ])
            .AddCheck<LogDirectoryHealthCheck>(
                "log-directory",
                tags:
                [
                    "storage",
                    "ready"
                ]);

        return services;
    }
}
