using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<UserAccount> Users { get; }
    DbSet<IdentityRole<Guid>> Roles { get; }
    DbSet<IdentityUserRole<Guid>> UserRoles { get; }
    DbSet<OneTimePassword> OneTimePasswords { get; }
    DbSet<CustomerDeliveryAddress> CustomerDeliveryAddresses { get; }
    DbSet<Measurement> Measurements { get; }
    DbSet<DesignRequest> DesignRequests { get; }
    DbSet<Design> Designs { get; }
    DbSet<DesignRevision> DesignRevisions { get; }
    DbSet<DesignReview> DesignReviews { get; }
    DbSet<DesignFile> DesignFiles { get; }
    DbSet<TechPack> TechPacks { get; }
    DbSet<FabricEstimate> FabricEstimates { get; }
    DbSet<PortfolioItem> PortfolioItems { get; }
    DbSet<Material> Materials { get; }
    DbSet<DesignMaterial> DesignMaterials { get; }
    DbSet<Order> Orders { get; }
    DbSet<Quotation> Quotations { get; }
    DbSet<QuotationMaterial> QuotationMaterials { get; }
    DbSet<ManufacturingCapability> ManufacturingCapabilities { get; }
    DbSet<DesignDraft> DesignDrafts { get; }
    DbSet<JourneyRequest> JourneyRequests { get; }
    DbSet<JourneyRequestEvent> JourneyRequestEvents { get; }
    DbSet<Attachment> Attachments { get; }
    DbSet<AttachmentReference> AttachmentReferences { get; }
    DbSet<MeasurementProfile> MeasurementProfiles { get; }
    DbSet<DesignCatalogOption> DesignCatalogOptions { get; }
    DbSet<DesignerAvailability> DesignerAvailabilities { get; }
    DbSet<IdempotencyRecord> IdempotencyRecords { get; }

    DatabaseFacade Database { get; }

    Task<int> SaveChangesAsync(CancellationToken ct);
}
