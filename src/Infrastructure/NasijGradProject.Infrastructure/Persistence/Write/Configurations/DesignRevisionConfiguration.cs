using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Infrastructure.Persistence.Write.Configurations;

public sealed class DesignRevisionConfiguration : IEntityTypeConfiguration<DesignRevision>
{
    public void Configure(EntityTypeBuilder<DesignRevision> builder)
    {
        builder.ToTable("DesignRevisions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.SpecJson).HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(4000);
        builder.Property(x => x.Instruction).HasMaxLength(4000);
        builder.Property(x => x.EngineUsed).HasMaxLength(64);

        builder.Property(x => x.FrontPngUrl).HasMaxLength(2048);
        builder.Property(x => x.FrontSvgUrl).HasMaxLength(2048);
        builder.Property(x => x.BackPngUrl).HasMaxLength(2048);
        builder.Property(x => x.BackSvgUrl).HasMaxLength(2048);
        builder.Property(x => x.FrontEditorialFlatUrl).HasMaxLength(2048);
        builder.Property(x => x.BackEditorialFlatUrl).HasMaxLength(2048);

        builder.HasIndex(x => new { x.DesignId, x.RevisionNumber }).IsUnique();

        builder.HasMany(x => x.TechPacks)
            .WithOne(x => x.DesignRevision)
            .HasForeignKey(x => x.DesignRevisionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.FabricEstimates)
            .WithOne(x => x.DesignRevision)
            .HasForeignKey(x => x.DesignRevisionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
