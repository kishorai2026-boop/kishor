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