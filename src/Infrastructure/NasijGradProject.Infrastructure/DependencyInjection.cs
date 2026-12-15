using System.Globalization;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Identity;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Interfaces;
using NasijGradProject.Infrastructure.AI;
using NasijGradProject.Infrastructure.Caching;
using NasijGradProject.Infrastructure.BackgroundJobs;
using NasijGradProject.Infrastructure.Email;
using NasijGradProject.Infrastructure.Persistence;
using NasijGradProject.Infrastructure.Persistence.Read;
using NasijGradProject.Infrastructure.Persistence.Repositories;
using NasijGradProject.Infrastructure.Persistence.Write;
using NasijGradProject.Infrastructure.Security;
using NasijGradProject.Infrastructure.Services;
using NasijGradProject.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace NasijGradProject.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        var directUrl = NormalizeConnectionString(
            Environment.GetEnvironmentVariable("DIRECT_URL") ?? configuration["DIRECT_URL"]);
        var databaseUrl = NormalizeConnectionString(
            Environment.GetEnvironmentVariable("DATABASE_URL") ?? configuration["DATABASE_URL"]);

        var writeConnection = NormalizeConnectionString(Environment.GetEnvironmentVariable("DB_CONNECTION_WRITE"))
            ?? NormalizeConnectionString(configuration.GetConnectionString("Write"))
            ?? directUrl
            ?? databaseUrl
            ?? NormalizeConnectionString(configuration.GetConnectionString("Default"));
        var readConnection = NormalizeConnectionString(Environment.GetEnvironmentVariable("DB_CONNECTION_READ"))
            ?? NormalizeConnectionString(configuration.GetConnectionString("Read"))
            ?? directUrl
            ?? databaseUrl
            ?? writeConnection;

        if (string.IsNullOrWhiteSpace(writeConnection))
            throw new InvalidOperationException(
                "No database connection configured. Set DIRECT_URL, DATABASE_URL, or DB_CONNECTION_WRITE/DB_CONNECTION_READ.");

        services.AddDbContext<WriteDbContext>(options => options.UseNpgsql(writeConnection));
        services.AddDbContext<ReadDbContext>(options => options.UseNpgsql(readConnection));

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<WriteDbContext>());
        services.AddScoped<IApplicationReadDbContext>(sp => sp.GetRequiredService<ReadDbContext>());
        services.AddSingleton<IPasswordHasher<UserAccount>>(new PasswordHasher<UserAccount>());

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ICacheService, CacheService>();
        services.AddScoped<ITokenService, JwtTokenService>();
        var hangfireConnection = directUrl ?? writeConnection!;
        services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UsePostgreSqlStorage(options =>
                options.UseNpgsqlConnection(hangfireConnection),
                new PostgreSqlStorageOptions { SchemaName = "hangfire" }));
        services.AddHangfireServer(options => options.WorkerCount = 1);
        services.AddScoped<IBackgroundJobs, HangfireBackgroundJobService>();
        services.AddSingleton<IDateTime, SystemDateTime>();

        var aiBaseUrl = Environment.GetEnvironmentVariable("NASIJ_AI_BASE_URL")
            ?? configuration["NASIJ_AI_BASE_URL"]
            ?? "https://nasijmain.onrender.com";
        var aiTimeout = ParseInt(
            Environment.GetEnvironmentVariable("NASIJ_AI_TIMEOUT_SECONDS")
            ?? configuration["NASIJ_AI_TIMEOUT_SECONDS"], 300);

        var aiOptions = new NasijAiOptions
        {
            BaseUrl = aiBaseUrl.TrimEnd('/') + "/",
            ApiKey = Environment.GetEnvironmentVariable("NASIJ_AI_API_KEY")
                ?? configuration["NASIJ_AI_API_KEY"],
            ImageTimeoutSeconds = aiTimeout,
            GenerationTimeoutSeconds = aiTimeout,
            MaxImageBytes = ParseInt(
                Environment.GetEnvironmentVariable("NASIJ_AI_MAX_IMAGE_MB")
                ?? configuration["NASIJ_AI_MAX_IMAGE_MB"], 10) * 1024L * 1024L
        };
        services.AddSingleton(aiOptions);

        services.AddHttpClient<INasijAiClient, NasijAiClient>(client =>
        {
            client.BaseAddress = new Uri(aiOptions.BaseUrl);
            // Per-request timeouts are enforced with a linked CancellationTokenSource.
            client.Timeout = Timeout.InfiniteTimeSpan;
        });

        var otpOptions = new OtpOptions
        {
            Secret = Environment.GetEnvironmentVariable("OTP_HASH_SECRET")
                ?? configuration["OTP_HASH_SECRET"]
                ?? "local-dev-only-otp-secret-change-me-0123456789",
            TtlMinutes = ParseInt(
                Environment.GetEnvironmentVariable("OTP_TTL_MINUTES") ?? configuration["OTP_TTL_MINUTES"], 10),
            MaxAttempts = ParseInt(
                Environment.GetEnvironmentVariable("OTP_MAX_ATTEMPTS") ?? configuration["OTP_MAX_ATTEMPTS"], 5)
        };
        services.AddSingleton(otpOptions);
        services.AddScoped<IOtpService, OtpService>();
        services.AddSingleton(EmailOptions.FromConfiguration(configuration));
        services.AddSingleton<ISmtpTransport, MailKitSmtpTransport>();
        services.AddScoped<IEmailSender, SmtpEmailService>();
        services.AddDistributedMemoryCache();
        services.AddHostedService<DatabaseInitializer>();

        // Journey attachments: local disk root, signed URL key and limits all come from configuration.
        var attachmentOptions = new AttachmentStorageOptions
        {
            Root = Environment.GetEnvironmentVariable("ATTACHMENTS_ROOT") ?? configuration["Attachments:Root"],
            UrlSigningKey = Environment.GetEnvironmentVariable("ATTACHMENTS_URL_SIGNING_KEY")
                ?? configuration["Attachments:UrlSigningKey"]
                ?? Environment.GetEnvironmentVariable("JWT_SECRET_KEY"),
            UrlTtlSeconds = ParseInt(
                Environment.GetEnvironmentVariable("ATTACHMENTS_URL_TTL_SECONDS")
                ?? configuration["Attachments:UrlTtlSeconds"], 300),
            MaxImageBytes = ParseInt(
                Environment.GetEnvironmentVariable("ATTACHMENTS_MAX_IMAGE_BYTES")
                ?? configuration["Attachments:MaxImageBytes"], 5 * 1024 * 1024),
            MaxAudioBytes = ParseInt(
                Environment.GetEnvironmentVariable("ATTACHMENTS_MAX_AUDIO_BYTES")
                ?? configuration["Attachments:MaxAudioBytes"], 10 * 1024 * 1024),
            AudioConsentText = Environment.GetEnvironmentVariable("ATTACHMENTS_AUDIO_CONSENT_TEXT")
                ?? configuration["Attachments:AudioConsentText"]
                ?? "I agree that my voice recording is used to understand my design idea."
        };
        services.AddSingleton(attachmentOptions);
        services.AddSingleton<IAttachmentStorage, LocalAttachmentStorage>();
        services.AddSingleton<IAttachmentUrlSigner, AttachmentUrlSigner>();

        return services;
    }

    private static int ParseInt(string? value, int fallback) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : fallback;

    private static string? NormalizeConnectionString(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var trimmed = value.Trim();
        if (!trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
            return ApplyPoolLimits(trimmed);

        var uri = new Uri(trimmed);
        var userInfo = uri.UserInfo.Split(':', 2);
        var user = Uri.UnescapeDataString(userInfo[0]);
        var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
        var database = uri.AbsolutePath.Trim('/');
        if (string.IsNullOrWhiteSpace(database))
            database = "postgres";

        var builder = new Npgsql.NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.IsDefaultPort ? 5432 : uri.Port,
            Database = database,
            Username = user,
            Password = password,
            SslMode = Npgsql.SslMode.Require
        };

        var query = uri.Query.TrimStart('?');
        if (string.IsNullOrWhiteSpace(query))
            return ApplyPoolLimits(builder.ConnectionString);

        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var kv = pair.Split('=', 2);
            var key = Uri.UnescapeDataString(kv[0]);
            var raw = kv.Length > 1 ? Uri.UnescapeDataString(kv[1]) : string.Empty;

            if (key.Equals("pgbouncer", StringComparison.OrdinalIgnoreCase) ||
                key.Equals("sslmode", StringComparison.OrdinalIgnoreCase))
                continue;

            builder[key] = raw;
        }

        return ApplyPoolLimits(builder.ConnectionString);
    }

    // Supabase's session pooler allows only 15 concurrent clients. The app, both DbContexts and
    // Hangfire share one Npgsql pool per connection string, so cap it well below that limit.
    private static string ApplyPoolLimits(string connectionString)
    {
        var builder = new Npgsql.NpgsqlConnectionStringBuilder(connectionString);
        if (!builder.ContainsKey("Maximum Pool Size"))
            builder.MaxPoolSize = 8;

        return builder.ConnectionString;
    }
}
