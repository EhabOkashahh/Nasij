using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Infrastructure.Persistence.Write.Configurations;

public sealed class MeasurementConfiguration : IEntityTypeConfiguration<Measurement>
{
    public void Configure(EntityTypeBuilder<Measurement> builder)
    {
        builder.ToTable("Measurements");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Label).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Unit).HasMaxLength(20);

        builder.Property(x => x.Height).HasPrecision(10, 2);
        builder.Property(x => x.Weight).HasPrecision(10, 2);
        builder.Property(x => x.Chest).HasPrecision(10, 2);
        builder.Property(x => x.Waist).HasPrecision(10, 2);
        builder.Property(x => x.Hip).HasPrecision(10, 2);
        builder.Property(x => x.ShoulderWidth).HasPrecision(10, 2);
        builder.Property(x => x.Inseam).HasPrecision(10, 2);
        builder.Property(x => x.SleeveLength).HasPrecision(10, 2);

        builder.HasIndex(x => x.CustomerId);

        builder.HasOne(x => x.Customer)
            .WithMany(x => x.Measurements)
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
