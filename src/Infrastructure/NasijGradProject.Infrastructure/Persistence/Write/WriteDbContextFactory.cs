using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace NasijGradProject.Infrastructure.Persistence.Write;

public sealed class WriteDbContextFactory : IDesignTimeDbContextFactory<WriteDbContext>
{
    public WriteDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<WriteDbContext>();
        var connectionString = Environment.GetEnvironmentVariable("DIRECT_URL")
            ?? Environment.GetEnvironmentVariable("DB_CONNECTION_WRITE")
            ?? "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=postgres";
        optionsBuilder.UseNpgsql(connectionString);
        return new WriteDbContext(optionsBuilder.Options);
    }
}
