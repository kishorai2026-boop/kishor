using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Noviq.Rtg.Infrastructure.Persistence;

public sealed class DesignTimeDbContextFactory
    : IDesignTimeDbContextFactory<RtgDbContext>
{
    public RtgDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("NOVIQ_RTG_CONNECTION_STRING")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=NoviqRtg;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";

        var options = new DbContextOptionsBuilder<RtgDbContext>()
            .UseSqlServer(
                connectionString,
                sql => {
                    sql.MigrationsAssembly(typeof(RtgDbContext).Assembly.FullName);
                    sql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null);
                })
            .Options;

        return new RtgDbContext(options);
    }
}