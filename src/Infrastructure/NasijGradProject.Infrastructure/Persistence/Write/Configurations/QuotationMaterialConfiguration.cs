using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Infrastructure.Persistence.Write.Configurations;

public sealed class QuotationMaterialConfiguration : IEntityTypeConfiguration<QuotationMaterial>
{
    public void Configure(EntityTypeBuilder<QuotationMaterial> builder)
    {
        builder.ToTable("QuotationMaterials");
        builder.HasKey(x => new { x.QuotationId, x.MaterialId });

        builder.HasIndex(x => x.MaterialId);

        builder.HasOne(x => x.Quotation)
            .WithMany(x => x.Materials)
            .HasForeignKey(x => x.QuotationId)
            .OnDelete(DeleteBehavior.Cascade);

        // Keep quotation cost lines intact; a material cannot be deleted while quoted.
        builder.HasOne(x => x.Material)
            .WithMany(x => x.QuotationMaterials)
            .HasForeignKey(x => x.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
