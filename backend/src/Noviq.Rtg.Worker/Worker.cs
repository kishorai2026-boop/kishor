using Noviq.Rtg.Worker.Health;

namespace Noviq.Rtg.Worker;

public sealed class Worker(
    ILogger<Worker> logger,
    WorkerHealthState healthState,
    WorkerHeartbeatFile heartbeatFile)
    : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        logger.LogInformation(
            "Worker execution started.");

        healthState.MarkRunning();

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                healthState.RecordHeartbeat();

                await heartbeatFile.WriteAsync(
                    healthState.Snapshot(),
                    stoppingToken);

                logger.LogDebug(
                    "Worker heartbeat at {TimestampUtc}. HealthFile={HealthFile}",
                    DateTimeOffset.UtcNow,
                    heartbeatFile.FilePath);

                await Task.Delay(
                    TimeSpan.FromSeconds(30),
                    stoppingToken);
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            healthState.MarkStopping();

            logger.LogInformation(
                "Worker cancellation requested.");
        }
        catch (Exception exception)
        {
            healthState.MarkFailed(
                exception);

            logger.LogCritical(
                exception,
                "Unhandled worker execution failure.");

            throw;
        }
        finally
        {
            healthState.MarkStopped();

            try
            {
                await heartbeatFile.WriteAsync(
                    healthState.Snapshot(),
                    CancellationToken.None);
            }
            catch (Exception exception)
            {
                logger.LogWarning(
                    exception,
                    "Unable to write final Worker health snapshot.");
            }

            logger.LogInformation(
                "Worker execution stopped.");
        }
    }
}
