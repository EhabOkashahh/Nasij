using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Infrastructure.Persistence.Read;
using NasijGradProject.Infrastructure.Persistence.Write;
using NasijGradProject.Infrastructure.Seed;

namespace NasijGradProject.Infrastructure.Persistence;

public sealed class DatabaseInitializer(
    IServiceScopeFactory scopeFactory,
    ILogger<DatabaseInitializer> logger) : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var services = scope.ServiceProvider;

                var writeDb = services.GetRequiredService<WriteDbContext>();
                var readDb = services.GetRequiredService<ReadDbContext>();
                var passwordHasher = services.GetRequiredService<IPasswordHasher<UserAccount>>();
                var configuration = services.GetRequiredService<IConfiguration>();

                await writeDb.Database.MigrateAsync(stoppingToken);
                await readDb.Database.MigrateAsync(stoppingToken);

                await IdentitySeeder.SeedAsync(
                    writeDb,
                    readDb,
                    passwordHasher,
                    configuration,
                    logger,
                    stoppingToken);

                logger.LogInformation("Database initialization completed.");
                return;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning(
                    ex,
                    "Database initialization failed. The API will stay up and /readyz will report Unhealthy; retrying in {RetryDelay}.",
                    RetryDelay);
            }

            try
            {
                await Task.Delay(RetryDelay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
