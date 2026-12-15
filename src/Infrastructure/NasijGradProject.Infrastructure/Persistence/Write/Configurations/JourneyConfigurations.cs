using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NasijGradProject.Domain.Design;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Infrastructure.Persistence.Write.Configurations;

public sealed class DesignDraftConfiguration : IEntityTypeConfiguration<DesignDraft>
{
    public void Configure(EntityTypeBuilder<DesignDraft> builder)
    {
        builder.ToTable("DesignDrafts");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.CurrentStep).HasMaxLength(40);
        builder.Property(x => x.BriefJson).HasColumnType("jsonb");
        builder.Property(x => x.Version).IsConcurrencyToken();

        builder.HasIndex(x => new { x.CustomerId, x.Status });

        builder.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class JourneyRequestConfiguration : IEntityTypeConfiguration<JourneyRequest>
{
    public void Configure(EntityTypeBuilder<JourneyRequest> builder)
    {
        builder.ToTable("JourneyRequests");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsConcurrencyToken();
        builder.Property(x => x.BriefSnapshotJson).HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.MeasurementSnapshotJson).HasColumnType("jsonb");

        // Exactly one request per draft, enforced by the database.
        builder.HasIndex(x => x.DraftId).IsUnique();
        builder.HasIndex(x => new { x.CustomerId, x.Status });
        builder.HasIndex(x => new { x.DesignerId, x.Status });

        builder.HasOne(x => x.Draft)
            .WithOne(x => x.Request)
            .HasForeignKey<JourneyRequest>(x => x.DraftId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class JourneyRequestEventConfiguration : IEntityTypeConfiguration<JourneyRequestEvent>
{
    public void Configure(EntityTypeBuilder<JourneyRequestEvent> builder)
    {
        builder.ToTable("JourneyRequestEvents");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ActorRole).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.FromStatus).HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.ToStatus).HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.Note).HasMaxLength(1000);

        builder.HasIndex(x => new { x.RequestId, x.CreatedAtUtc });

        builder.HasOne(x => x.Request)
            .WithMany(x => x.Events)
            .HasForeignKey(x => x.RequestId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AttachmentConfiguration : IEntityTypeConfiguration<Attachment>
{
    public void Configure(EntityTypeBuilder<Attachment> builder)
    {
        builder.ToTable("Attachments");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Purpose).HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
        builder.Property(x => x.StorageKey).HasMaxLength(300).IsRequired();
        builder.Property(x => x.OriginalFileName).HasMaxLength(255);

        builder.HasIndex(x => new { x.CustomerId, x.Purpose, x.Status });

        builder.HasOne<Customer>()
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AttachmentReferenceConfiguration : IEntityTypeConfiguration<AttachmentReference>
{
    public void Configure(EntityTypeBuilder<AttachmentReference> builder)
    {
        builder.ToTable("AttachmentReferences");
        builder.HasKey(x => x.Id);

        // Restrict: a referenced attachment can never be deleted.
        builder.HasOne(x => x.Attachment)
            .WithMany(x => x.References)
            .HasForeignKey(x => x.AttachmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Draft)
            .WithMany(x => x.AttachmentReferences)
            .HasForeignKey(x => x.DraftId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Request)
            .WithMany(x => x.AttachmentReferences)
            .HasForeignKey(x => x.RequestId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.AttachmentId, x.DraftId })
            .IsUnique()
            .HasFilter("\"DraftId\" IS NOT NULL");
        builder.HasIndex(x => new { x.AttachmentId, x.RequestId })
            .IsUnique()
            .HasFilter("\"RequestId\" IS NOT NULL");
        builder.HasIndex(x => x.DraftId);
        builder.HasIndex(x => x.RequestId);
    }
}

public sealed class MeasurementProfileConfiguration : IEntityTypeConfiguration<MeasurementProfile>
{
    public void Configure(EntityTypeBuilder<MeasurementProfile> builder)
    {
        builder.ToTable("MeasurementProfiles");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Method).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Unit).HasConversion<string>().HasMaxLength(10);
        builder.Property(x => x.Garment).HasMaxLength(40);

        builder.Property(x => x.Chest).HasPrecision(10, 2);
        builder.Property(x => x.Waist).HasPrecision(10, 2);
        builder.Property(x => x.Shoulder).HasPrecision(10, 2);
        builder.Property(x => x.Arm).HasPrecision(10, 2);
        builder.Property(x => x.Hips).HasPrecision(10, 2);
        builder.Property(x => x.Height).HasPrecision(10, 2);

        builder.HasIndex(x => x.CustomerId).IsUnique();

        builder.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class DesignCatalogOptionConfiguration : IEntityTypeConfiguration<DesignCatalogOption>
{
    public void Configure(EntityTypeBuilder<DesignCatalogOption> builder)
    {
        builder.ToTable("DesignCatalogOptions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Garment).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Category).HasMaxLength(20).IsRequired();
        builder.Property(x => x.SubKey).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Key).HasMaxLength(80).IsRequired();
        builder.Property(x => x.NameEn).HasMaxLength(120).IsRequired();
        builder.Property(x => x.NameAr).HasMaxLength(120).IsRequired();

        builder.HasIndex(x => new { x.Garment, x.Category, x.SubKey, x.Key }).IsUnique();

        builder.HasData(DesignCatalogSeed.Options);
    }
}

public sealed class DesignerAvailabilityConfiguration : IEntityTypeConfiguration<DesignerAvailability>
{
    public void Configure(EntityTypeBuilder<DesignerAvailability> builder)
    {
        builder.ToTable("DesignerAvailabilities");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Garment).HasMaxLength(40).IsRequired();

        builder.HasIndex(x => new { x.DesignerId, x.Garment }).IsUnique();

        builder.HasOne<Designer>()
            .WithMany()
            .HasForeignKey(x => x.DesignerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
{
    public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
    {
        builder.ToTable("IdempotencyRecords");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Scope).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Key).HasMaxLength(200).IsRequired();
        builder.Property(x => x.RequestHash).HasMaxLength(64).IsRequired();
        builder.Property(x => x.ResponseJson).HasColumnType("jsonb").IsRequired();

        builder.HasIndex(x => new { x.CustomerId, x.Scope, x.Key }).IsUnique();
    }
}
