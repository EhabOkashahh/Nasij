using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Infrastructure.Persistence.Read;
using NasijGradProject.Infrastructure.Persistence.Write;

namespace NasijGradProject.Tests;

internal static class TestDb
{
    public static WriteDbContext CreateWriteDb()
    {
        var options = new DbContextOptionsBuilder<WriteDbContext>()
            .UseInMemoryDatabase($"write-{Guid.NewGuid()}")
            .Options;

        return new WriteDbContext(options);
    }

    public static ReadDbContext CreateReadDb()
    {
        var options = new DbContextOptionsBuilder<ReadDbContext>()
            .UseInMemoryDatabase($"read-{Guid.NewGuid()}")
            .Options;

        return new ReadDbContext(options);
    }

    public static async Task SeedRolesAsync(WriteDbContext db)
    {
        foreach (var role in Enum.GetValues<Role>())
        {
            db.Roles.Add(new IdentityRole<Guid>
            {
                Id = Guid.NewGuid(),
                Name = role.ToString(),
                NormalizedName = role.ToString().ToUpperInvariant(),
                ConcurrencyStamp = Guid.NewGuid().ToString()
            });
        }

        await db.SaveChangesAsync();
    }
}
