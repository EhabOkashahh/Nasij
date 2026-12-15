// Dev-only seeder for the customer design journey smoke run. NOT part of the API publish output.
// It refuses to run against any host that is not a local PostgreSQL server (127.0.0.1, localhost, ::1).
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Features.Auth;
using NasijGradProject.Domain.Design;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Infrastructure.Persistence.Read;
using NasijGradProject.Infrastructure.Persistence.Write;
using Npgsql;

var connectionString = Environment.GetEnvironmentVariable("DB_CONNECTION_WRITE");
if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine("Refused: set DB_CONNECTION_WRITE to a disposable local PostgreSQL database.");
    return 2;
}

if (!IsLocal(connectionString))
{
    Console.Error.WriteLine("Refused: this dev seeder runs only against a local database (127.0.0.1, localhost or ::1).");
    return 3;
}

var readConnectionString = Environment.GetEnvironmentVariable("DB_CONNECTION_READ");
if (string.IsNullOrWhiteSpace(readConnectionString)) readConnectionString = connectionString;
if (!IsLocal(readConnectionString))
{
    Console.Error.WriteLine("Refused: the read connection is not local.");
    return 3;
}

var password = Environment.GetEnvironmentVariable("DEV_SEED_PASSWORD") ?? "Smoke-Pass-1234!";

await using var writeDb = new WriteDbContext(new DbContextOptionsBuilder<WriteDbContext>().UseNpgsql(connectionString).Options);
await using var readDb = new ReadDbContext(new DbContextOptionsBuilder<ReadDbContext>().UseNpgsql(readConnectionString).Options);

await writeDb.Database.MigrateAsync();
await readDb.Database.MigrateAsync();

// 1. Design catalog (reference data; no longer seeded by a migration).
var existingCatalogIds = await writeDb.DesignCatalogOptions.Select(o => o.Id).ToListAsync();
foreach (var option in DesignCatalogSeed.Options.Where(o => !existingCatalogIds.Contains(o.Id)))
    writeDb.DesignCatalogOptions.Add(option);

// 2. Designer availability for every existing designer.
var designerIds = await writeDb.Users.OfType<Designer>().Select(d => d.Id).ToListAsync();
var existingAvailability = await writeDb.DesignerAvailabilities
    .Select(a => new { a.DesignerId, a.Garment }).ToListAsync();
foreach (var designerId in designerIds)
foreach (var garment in JourneyCatalog.Garments)
{
    if (existingAvailability.Any(a => a.DesignerId == designerId && a.Garment == garment)) continue;
    writeDb.DesignerAvailabilities.Add(new DesignerAvailability
    {
        DesignerId = designerId,
        Garment = garment,
        IsAvailable = true
    });
}

// 3. Disposable smoke accounts.
var hasher = new PasswordHasher<UserAccount>();
var created = new List<UserAccount>();

UserAccount? EnsureUser(string email, Func<UserAccount> factory)
{
    var normalized = email.ToUpperInvariant();
    var existing = writeDb.Users.FirstOrDefault(u => u.NormalizedEmail == normalized);
    if (existing is not null) return null;
    var user = factory();
    user.PasswordHash = hasher.HashPassword(user, password);
    writeDb.Users.Add(user);
    return user;
}

var customer = new Customer
{
    Name = "Smoke Customer",
    Email = "smoke.customer@nasij.local",
    NormalizedEmail = "SMOKE.CUSTOMER@NASIJ.LOCAL",
    Role = Role.Customer,
    AccountStatus = AccountStatus.Active,
    CustomerType = CustomerType.Individual
};
var otherCustomer = new Customer
{
    Name = "Smoke Other",
    Email = "smoke.other@nasij.local",
    NormalizedEmail = "SMOKE.OTHER@NASIJ.LOCAL",
    Role = Role.Customer,
    AccountStatus = AccountStatus.Active,
    CustomerType = CustomerType.Individual
};
var designer = new Designer
{
    Name = "Smoke Designer",
    Email = "smoke.designer@nasij.local",
    NormalizedEmail = "SMOKE.DESIGNER@NASIJ.LOCAL",
    Role = Role.Designer,
    AccountStatus = AccountStatus.Active,
    Specialization = "Tailoring",
    Bio = "Local smoke designer",
    ExperienceYears = 5
};

foreach (var user in new UserAccount[] { customer, otherCustomer, designer })
{
    var added = EnsureUser(user.Email, () => user);
    if (added is null) continue;
    created.Add(added);
}

await writeDb.SaveChangesAsync();

// Availability rows for newly created designers.
foreach (var createdDesigner in created.OfType<Designer>())
foreach (var garment in JourneyCatalog.Garments)
{
    writeDb.DesignerAvailabilities.Add(new DesignerAvailability
    {
        DesignerId = createdDesigner.Id,
        Garment = garment,
        IsAvailable = true
    });
}

if (created.Count > 0) await writeDb.SaveChangesAsync();

// Sync the read model so discovery queries see the seeded users.
foreach (var email in new[] { customer.Email, otherCustomer.Email, designer.Email })
{
    var user = await writeDb.Users.FirstAsync(u => u.NormalizedEmail == email.ToUpperInvariant());
    try
    {
        await UserSummarySync.UpsertAsync(readDb, user, CancellationToken.None);
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"Read-model sync failed for {email}: {ex.GetType().Name}");
    }
}

Console.WriteLine($"Catalog rows: {(await writeDb.DesignCatalogOptions.CountAsync())}");
Console.WriteLine($"Designer availability rows: {(await writeDb.DesignerAvailabilities.CountAsync())}");
Console.WriteLine($"Customer: {customer.Email} ({customer.Id})");
Console.WriteLine($"Other customer: {otherCustomer.Email} ({otherCustomer.Id})");
Console.WriteLine($"Designer: {designer.Email} ({designer.Id})");
return 0;

static bool IsLocal(string connectionString)
{
    try
    {
        if (connectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
            connectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            var uri = new Uri(connectionString);
            return IsLocalHost(uri.Host);
        }

        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        return IsLocalHost(builder.Host);
    }
    catch
    {
        return false;
    }
}

static bool IsLocalHost(string? host) =>
    string.Equals(host, "127.0.0.1", StringComparison.OrdinalIgnoreCase) ||
    string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) ||
    string.Equals(host, "::1", StringComparison.OrdinalIgnoreCase);
