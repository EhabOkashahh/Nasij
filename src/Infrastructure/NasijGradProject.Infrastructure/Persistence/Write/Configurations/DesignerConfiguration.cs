using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Infrastructure.Persistence.Write.Configurations;

public sealed class DesignerConfiguration : IEntityTypeConfiguration<Designer>
{
    public void Configure(EntityTypeBuilder<Designer> builder)
    {
        builder.ToTable("Designers");
        builder.Property(x => x.Specialization).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Bio).HasMaxLength(2000);
        builder.Property(x => x.ExperienceYears).HasColumnName("Experience");
    }
}
