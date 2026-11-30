using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Infrastructure.Persistence.Write.Configurations;

namespace NasijGradProject.Infrastructure.Persistence.Write;

public class WriteDbContext(DbContextOptions<WriteDbContext> options) : DbContext(options), IApplicationDbContext
{
    public DbSet<UserAccount> Users => Set<UserAccount>();
    public DbSet<IdentityRole<Guid>> Roles => Set<IdentityRole<Guid>>();
    public DbSet<IdentityUserRole<Guid>> UserRoles => Set<IdentityUserRole<Guid>>();
    public DbSet<OneTimePassword> OneTimePasswords => Set<OneTimePassword>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema("write");

        builder.ApplyConfiguration(new UserAccountConfiguration());
        builder.ApplyConfiguration(new CustomerConfiguration());
        builder.ApplyConfiguration(new DesignerConfiguration());
        builder.ApplyConfiguration(new FactoryConfiguration());
        builder.ApplyConfiguration(new AdminConfiguration());
        builder.ApplyConfiguration(new IdentityRoleConfiguration());
        builder.ApplyConfiguration(new IdentityUserRoleConfiguration());
        builder.ApplyConfiguration(new OneTimePasswordConfiguration());
    }

    public override int SaveChanges()
    {
        ApplyUpdateTimestamps();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyUpdateTimestamps();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void ApplyUpdateTimestamps()
    {
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Modified)
                entry.Entity.UpdatedAtUtc = DateTime.UtcNow;
        }
    }
}
