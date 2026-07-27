namespace Noviq.Rtg.Worker;

public sealed class Worker(
    ILogger<Worker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        logger.LogInformation(
            "Worker execution started.");

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                logger.LogDebug(
                    "Worker heartbeat at {TimestampUtc}.",
                    DateTimeOffset.UtcNow);

                await Task.Delay(
                    TimeSpan.FromSeconds(30),
                    stoppingToken);
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation(
                "Worker cancellation requested.");
        }
        catch (Exception exception)
        {
            logger.LogCritical(
                exception,
                "Unhandled worker execution failure.");

            throw;
        }
        finally
        {
            logger.LogInformation(
                "Worker execution stopped.");
        }
    }
}
