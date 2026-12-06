using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Infrastructure.Persistence.Write.Configurations;

public sealed class MaterialConfiguration : IEntityTypeConfiguration<Material>
{
    public void Configure(EntityTypeBuilder<Material> builder)
    {
        builder.ToTable("Materials");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Composition).HasMaxLength(500);
        builder.Property(x => x.Cost).HasPrecision(18, 2);
        builder.Property(x => x.Color).HasMaxLength(100);
        builder.Property(x => x.Supplier).HasMaxLength(200);
        builder.Property(x => x.Availability).HasConversion<int>();
        builder.Property(x => x.PhysicalProperties).HasMaxLength(2000);

        builder.HasIndex(x => x.Name);
    }
}
