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
    ILogger<DatabaseInitializer> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var services = scope.ServiceProvider;

        var writeDb = services.GetRequiredService<WriteDbContext>();
        var readDb = services.GetRequiredService<ReadDbContext>();
        var passwordHasher = services.GetRequiredService<IPasswordHasher<UserAccount>>();
        var configuration = services.GetRequiredService<IConfiguration>();

        await writeDb.Database.MigrateAsync(cancellationToken);
        await readDb.Database.MigrateAsync(cancellationToken);

        await IdentitySeeder.SeedAsync(
            writeDb,
            readDb,
            passwordHasher,
            configuration,
            logger,
            cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
