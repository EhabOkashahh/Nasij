using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Infrastructure.Persistence.Write.Configurations;

public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers");
        builder.Property(x => x.CustomerType).HasColumnName("Type").HasConversion<int>();
        builder.Property(x => x.Preferences).HasMaxLength(4000);
        builder.Property(x => x.City).HasMaxLength(100);
        builder.Property(x => x.Country).HasMaxLength(100);

        builder.HasOne(x => x.DeliveryAddress)
            .WithOne(x => x.Customer)
            .HasForeignKey<CustomerDeliveryAddress>(x => x.CustomerUserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
