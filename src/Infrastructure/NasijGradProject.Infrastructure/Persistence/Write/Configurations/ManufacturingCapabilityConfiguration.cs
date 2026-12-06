using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Infrastructure.Persistence.Write.Configurations;

public sealed class ManufacturingCapabilityConfiguration : IEntityTypeConfiguration<ManufacturingCapability>
{
    public void Configure(EntityTypeBuilder<ManufacturingCapability> builder)
    {
        builder.ToTable("ManufacturingCapabilities");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000);

        builder.HasIndex(x => x.FactoryId);

        builder.HasOne(x => x.Factory)
            .WithMany(x => x.ManufacturingCapabilities)
            .HasForeignKey(x => x.FactoryId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
