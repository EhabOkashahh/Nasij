using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Infrastructure.Persistence.Write.Configurations;

public sealed class PortfolioItemConfiguration : IEntityTypeConfiguration<PortfolioItem>
{
    public void Configure(EntityTypeBuilder<PortfolioItem> builder)
    {
        builder.ToTable("PortfolioItems");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ItemNumber).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000);
        builder.Property(x => x.FilePath).HasMaxLength(2048);

        builder.HasIndex(x => x.ItemNumber).IsUnique();
        builder.HasIndex(x => x.DesignerId);

        builder.HasOne(x => x.Designer)
            .WithMany(x => x.PortfolioItems)
            .HasForeignKey(x => x.DesignerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
