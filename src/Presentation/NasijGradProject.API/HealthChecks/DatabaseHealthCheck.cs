using NasijGradProject.Infrastructure.Persistence.Read;
using NasijGradProject.Infrastructure.Persistence.Write;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace NasijGradProject.API.HealthChecks;

public class DatabaseHealthCheck(
    WriteDbContext writeDb,
    ReadDbContext readDb,
    ILogger<DatabaseHealthCheck> logger) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var writeReachable = await writeDb.Database.CanConnectAsync(cancellationToken);
            var readReachable = await readDb.Database.CanConnectAsync(cancellationToken);

            return writeReachable && readReachable
                ? HealthCheckResult.Healthy("Write and read databases are reachable.")
                : HealthCheckResult.Unhealthy(
                    $"Write reachable: {writeReachable}; read reachable: {readReachable}.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Database health check failed");
            return HealthCheckResult.Unhealthy("Database check threw an exception.", ex);
        }
    }
}
