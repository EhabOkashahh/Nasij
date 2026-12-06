using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Infrastructure.Persistence.Write.Configurations;

public sealed class CustomerDeliveryAddressConfiguration : IEntityTypeConfiguration<CustomerDeliveryAddress>
{
    public void Configure(EntityTypeBuilder<CustomerDeliveryAddress> builder)
    {
        builder.ToTable("CustomerDeliveryAddresses");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.RecipientName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Line1).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Line2).HasMaxLength(300);
        builder.Property(x => x.City).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Region).HasMaxLength(100);
        builder.Property(x => x.PostalCode).HasMaxLength(30);
        builder.Property(x => x.CountryCode).HasMaxLength(10).IsRequired();

        builder.HasIndex(x => x.CustomerUserId).IsUnique();
    }
}
