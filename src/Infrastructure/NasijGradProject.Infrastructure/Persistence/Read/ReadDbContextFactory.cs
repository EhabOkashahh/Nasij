using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace NasijGradProject.Infrastructure.Persistence.Read;

public sealed class ReadDbContextFactory : IDesignTimeDbContextFactory<ReadDbContext>
{
    public ReadDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ReadDbContext>();
        var connectionString = Environment.GetEnvironmentVariable("DIRECT_URL")
            ?? Environment.GetEnvironmentVariable("DB_CONNECTION_READ")
            ?? "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=postgres";
        optionsBuilder.UseNpgsql(connectionString);
        return new ReadDbContext(optionsBuilder.Options);
    }
}
