using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NasijGradProject.Application.Features.Auth;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Infrastructure.Persistence.Read;
using NasijGradProject.Infrastructure.Persistence.Write;

namespace NasijGradProject.Infrastructure.Seed;

public static class IdentitySeeder
{
    public static async Task SeedAsync(
        WriteDbContext writeDb,
        ReadDbContext readDb,
        IPasswordHasher<UserAccount> passwordHasher,
        IConfiguration configuration,
        ILogger logger,
        CancellationToken ct)
    {
        await SeedRolesAsync(writeDb, ct);
        await SeedAdminAsync(writeDb, readDb, passwordHasher, configuration, logger, ct);
    }

    private static async Task SeedRolesAsync(WriteDbContext writeDb, CancellationToken ct)
    {
        foreach (var role in Enum.GetValues<Role>())
        {
            var normalizedName = role.ToString().ToUpperInvariant();

            if (await writeDb.Roles.AnyAsync(x => x.NormalizedName == normalizedName, ct))
                continue;

            writeDb.Roles.Add(new IdentityRole<Guid>
            {
                Id = Guid.NewGuid(),
                Name = role.ToString(),
                NormalizedName = normalizedName,
                ConcurrencyStamp = Guid.NewGuid().ToString()
            });
        }

        await writeDb.SaveChangesAsync(ct);
    }

    private static async Task SeedAdminAsync(
        WriteDbContext writeDb,
        ReadDbContext readDb,
        IPasswordHasher<UserAccount> passwordHasher,
        IConfiguration configuration,
        ILogger logger,
        CancellationToken ct)
    {
        var email = configuration["ADMIN_EMAIL"];
        var password = configuration["ADMIN_PASSWORD"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return;

        var normalizedEmail = email.Trim().ToUpperInvariant();

        if (await writeDb.Users.AnyAsync(x => x.NormalizedEmail == normalizedEmail, ct))
            return;

        var adminRole = await writeDb.Roles
            .FirstAsync(x => x.NormalizedName == Role.Admin.ToString().ToUpperInvariant(), ct);

        var admin = new Admin
        {
            Name = configuration["ADMIN_NAME"] ?? "System Administrator",
            Email = email.Trim(),
            NormalizedEmail = normalizedEmail,
            AccountStatus = AccountStatus.Active,
            Role = Role.Admin,
            AdminRole = AdminRole.Owner
        };

        admin.PasswordHash = passwordHasher.HashPassword(admin, password);

        writeDb.Users.Add(admin);
        writeDb.UserRoles.Add(new IdentityUserRole<Guid>
        {
            UserId = admin.Id,
            RoleId = adminRole.Id
        });

        await writeDb.SaveChangesAsync(ct);

        try
        {
            await UserSummarySync.UpsertAsync(readDb, admin, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Seeded admin {AdminId} but failed to sync the read model", admin.Id);
        }
    }
}
