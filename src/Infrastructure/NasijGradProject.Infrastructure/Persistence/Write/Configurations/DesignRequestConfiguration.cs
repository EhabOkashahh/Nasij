using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Infrastructure.Persistence.Write.Configurations;

public sealed class DesignRequestConfiguration : IEntityTypeConfiguration<DesignRequest>
{
    public void Configure(EntityTypeBuilder<DesignRequest> builder)
    {
        builder.ToTable("DesignRequests");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000);
        builder.Property(x => x.ProductCategory).HasMaxLength(100);
        builder.Property(x => x.Budget).HasPrecision(18, 2);

        builder.HasIndex(x => x.CustomerId);

        // Keep the customer's brief history; designs connected to a request are detached
        // (SetNull) if the request itself is ever deleted.
        builder.HasOne(x => x.Customer)
            .WithMany(x => x.DesignRequests)
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
