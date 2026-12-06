using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Infrastructure.Persistence.Write.Configurations;

public sealed class QuotationConfiguration : IEntityTypeConfiguration<Quotation>
{
    public void Configure(EntityTypeBuilder<Quotation> builder)
    {
        builder.ToTable("Quotations");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Status).HasConversion<int>();
        builder.Property(x => x.Price).HasPrecision(18, 2);

        builder.HasIndex(x => x.OrderId);
        builder.HasIndex(x => x.FactoryId);
        builder.HasIndex(x => x.Status);

        // Quotations are commercial records; an order or factory deletion must not erase them.
        builder.HasOne(x => x.Order)
            .WithMany(x => x.Quotations)
            .HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Factory)
            .WithMany(x => x.Quotations)
            .HasForeignKey(x => x.FactoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
