using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Infrastructure.Persistence.Write.Configurations;

public sealed class TechPackConfiguration : IEntityTypeConfiguration<TechPack>
{
    public void Configure(EntityTypeBuilder<TechPack> builder)
    {
        builder.ToTable("TechPacks");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.StyleId).HasMaxLength(64);
        builder.Property(x => x.Status).HasMaxLength(32).IsRequired();
        builder.Property(x => x.HtmlUrl).HasMaxLength(2048);
        builder.Property(x => x.PdfUrl).HasMaxLength(2048);
        builder.Property(x => x.SvgUrl).HasMaxLength(2048);
        builder.Property(x => x.ImageUrl).HasMaxLength(2048);
        builder.Property(x => x.ResponseJson).HasColumnType("jsonb").IsRequired();

        builder.HasIndex(x => x.DesignRevisionId);
        builder.HasIndex(x => x.StyleId);
    }
}
