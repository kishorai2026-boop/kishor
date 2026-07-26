using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Noviq.Rtg.Infrastructure.Persistence;

public sealed class DbInitializer(
    RtgDbContext dbContext,
    ILogger<DbInitializer> logger)
{
    public async Task InitializeAsync(
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Applying Noviq RTG database migrations.");
        await dbContext.Database.MigrateAsync(cancellationToken);
        logger.LogInformation("Noviq RTG database migrations completed.");
    }
}