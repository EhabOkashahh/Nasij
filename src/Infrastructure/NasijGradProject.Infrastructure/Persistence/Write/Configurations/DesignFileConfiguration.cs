using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Infrastructure.Persistence.Write.Configurations;

public sealed class DesignFileConfiguration : IEntityTypeConfiguration<DesignFile>
{
    public void Configure(EntityTypeBuilder<DesignFile> builder)
    {
        builder.ToTable("DesignFiles");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.FileType).HasMaxLength(50).IsRequired();
        builder.Property(x => x.FilePath).HasMaxLength(2048).IsRequired();
        builder.Property(x => x.FileName).HasMaxLength(255);

        builder.HasIndex(x => x.DesignId);

        builder.HasOne(x => x.Design)
            .WithMany(x => x.Files)
            .HasForeignKey(x => x.DesignId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
