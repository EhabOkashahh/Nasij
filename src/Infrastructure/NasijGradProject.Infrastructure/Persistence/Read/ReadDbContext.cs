using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Infrastructure.Persistence.Read.Configurations;

namespace NasijGradProject.Infrastructure.Persistence.Read;

public class ReadDbContext(DbContextOptions<ReadDbContext> options) : DbContext(options), IApplicationReadDbContext
{
    public DbSet<UserSummary> UserSummaries => Set<UserSummary>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema("read");
        builder.ApplyConfiguration(new UserSummaryConfiguration());
    }
}
