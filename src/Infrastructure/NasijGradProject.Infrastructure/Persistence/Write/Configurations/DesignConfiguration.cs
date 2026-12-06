using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Infrastructure.Persistence.Write.Configurations;

public sealed class DesignConfiguration : IEntityTypeConfiguration<Design>
{
    public void Configure(EntityTypeBuilder<Design> builder)
    {
        builder.ToTable("Designs");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000);
        builder.Property(x => x.Version).HasDefaultValue(1);
        builder.Property(x => x.Status).HasConversion<int>();

        builder.HasIndex(x => x.DesignerId);
        builder.HasIndex(x => new { x.DesignerId, x.Status });
        builder.HasIndex(x => x.RequestId);

        // Designs are creative IP and may be referenced by revisions/tech packs; do not
        // erase them when a designer account is removed.
        builder.HasOne(x => x.Designer)
            .WithMany(x => x.Designs)
            .HasForeignKey(x => x.DesignerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Request)
            .WithMany(x => x.Designs)
            .HasForeignKey(x => x.RequestId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(x => x.Revisions)
            .WithOne(x => x.Design)
            .HasForeignKey(x => x.DesignId)
            .OnDelete(DeleteBehavior.Cascade);

        // Reviews are the audit trail of design decisions; deleting a design must not
        // silently remove that history.
        builder.HasMany(x => x.Reviews)
            .WithOne(x => x.Design)
            .HasForeignKey(x => x.DesignId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Files)
            .WithOne(x => x.Design)
            .HasForeignKey(x => x.DesignId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
