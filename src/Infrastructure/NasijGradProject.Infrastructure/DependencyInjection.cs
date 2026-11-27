using Hangfire;
using Microsoft.AspNetCore.Identity;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Interfaces;
using NasijGradProject.Infrastructure.Caching;
using NasijGradProject.Infrastructure.BackgroundJobs;
using NasijGradProject.Infrastructure.Email;
using NasijGradProject.Infrastructure.Persistence;
using NasijGradProject.Infrastructure.Persistence.Read;
using NasijGradProject.Infrastructure.Persistence.Repositories;
using NasijGradProject.Infrastructure.Persistence.Write;
using NasijGradProject.Infrastructure.Security;
using NasijGradProject.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace NasijGradProject.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        var writeConnection = Environment.GetEnvironmentVariable("DB_CONNECTION_WRITE")
            ?? configuration.GetConnectionString("Write")
            ?? configuration.GetConnectionString("Default");
        var readConnection = Environment.GetEnvironmentVariable("DB_CONNECTION_READ")
            ?? configuration.GetConnectionString("Read")
            ?? writeConnection;

        services.AddDbContext<WriteDbContext>(options => options.UseSqlServer(writeConnection));
        services.AddDbContext<ReadDbContext>(options => options.UseSqlServer(readConnection));

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<WriteDbContext>());
        services.AddScoped<IApplicationReadDbContext>(sp => sp.GetRequiredService<ReadDbContext>());
        services.AddSingleton<IPasswordHasher<UserAccount>>(new PasswordHasher<UserAccount>());

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ICacheService, CacheService>();
        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddHangfire(config => config.UseSqlServerStorage(writeConnection));
        services.AddHangfireServer();
        services.AddScoped<IBackgroundJobs, HangfireBackgroundJobService>();
        services.AddSingleton<IDateTime, SystemDateTime>();
        services.AddHttpClient<ResendEmailService>();
        services.AddScoped<IEmailSender>(sp => sp.GetRequiredService<ResendEmailService>());
        services.AddDistributedMemoryCache();
        services.AddHostedService<DatabaseInitializer>();

        return services;
    }
}
