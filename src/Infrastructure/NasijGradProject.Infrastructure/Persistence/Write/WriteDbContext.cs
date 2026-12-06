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
    public DbSet<CustomerDeliveryAddress> CustomerDeliveryAddresses => Set<CustomerDeliveryAddress>();
    public DbSet<Measurement> Measurements => Set<Measurement>();
    public DbSet<DesignRequest> DesignRequests => Set<DesignRequest>();
    public DbSet<Design> Designs => Set<Design>();
    public DbSet<DesignRevision> DesignRevisions => Set<DesignRevision>();
    public DbSet<DesignReview> DesignReviews => Set<DesignReview>();
    public DbSet<DesignFile> DesignFiles => Set<DesignFile>();
    public DbSet<TechPack> TechPacks => Set<TechPack>();
    public DbSet<FabricEstimate> FabricEstimates => Set<FabricEstimate>();
    public DbSet<PortfolioItem> PortfolioItems => Set<PortfolioItem>();
    public DbSet<Material> Materials => Set<Material>();
    public DbSet<DesignMaterial> DesignMaterials => Set<DesignMaterial>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Quotation> Quotations => Set<Quotation>();
    public DbSet<QuotationMaterial> QuotationMaterials => Set<QuotationMaterial>();
    public DbSet<ManufacturingCapability> ManufacturingCapabilities => Set<ManufacturingCapability>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema("write");

        builder.ApplyConfiguration(new UserAccountConfiguration());
        builder.ApplyConfiguration(new CustomerConfiguration());
        builder.ApplyConfiguration(new CustomerDeliveryAddressConfiguration());
        builder.ApplyConfiguration(new MeasurementConfiguration());
        builder.ApplyConfiguration(new DesignRequestConfiguration());
        builder.ApplyConfiguration(new DesignerConfiguration());
        builder.ApplyConfiguration(new FactoryConfiguration());
        builder.ApplyConfiguration(new AdminConfiguration());
        builder.ApplyConfiguration(new IdentityRoleConfiguration());
        builder.ApplyConfiguration(new IdentityUserRoleConfiguration());
        builder.ApplyConfiguration(new OneTimePasswordConfiguration());
        builder.ApplyConfiguration(new DesignConfiguration());
        builder.ApplyConfiguration(new DesignRevisionConfiguration());
        builder.ApplyConfiguration(new DesignReviewConfiguration());
        builder.ApplyConfiguration(new DesignFileConfiguration());
        builder.ApplyConfiguration(new TechPackConfiguration());
        builder.ApplyConfiguration(new FabricEstimateConfiguration());
        builder.ApplyConfiguration(new PortfolioItemConfiguration());
        builder.ApplyConfiguration(new MaterialConfiguration());
        builder.ApplyConfiguration(new DesignMaterialConfiguration());
        builder.ApplyConfiguration(new OrderConfiguration());
        builder.ApplyConfiguration(new QuotationConfiguration());
        builder.ApplyConfiguration(new QuotationMaterialConfiguration());
        builder.ApplyConfiguration(new ManufacturingCapabilityConfiguration());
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
