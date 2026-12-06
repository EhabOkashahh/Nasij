using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Infrastructure.Persistence.Write.Configurations;

public sealed class DesignMaterialConfiguration : IEntityTypeConfiguration<DesignMaterial>
{
    public void Configure(EntityTypeBuilder<DesignMaterial> builder)
    {
        builder.ToTable("DesignMaterials");
        builder.HasKey(x => new { x.DesignId, x.MaterialId });

        builder.HasIndex(x => x.MaterialId);

        builder.HasOne(x => x.Design)
            .WithMany(x => x.Materials)
            .HasForeignKey(x => x.DesignId)
            .OnDelete(DeleteBehavior.Cascade);

        // A material can be part of costing history; block deleting it while designs use it.
        builder.HasOne(x => x.Material)
            .WithMany(x => x.DesignMaterials)
            .HasForeignKey(x => x.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
