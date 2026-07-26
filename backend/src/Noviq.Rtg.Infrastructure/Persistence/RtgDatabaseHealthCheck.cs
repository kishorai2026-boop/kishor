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