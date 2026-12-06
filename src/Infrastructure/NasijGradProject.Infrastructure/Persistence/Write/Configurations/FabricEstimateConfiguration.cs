using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Infrastructure.Persistence.Write.Configurations;

public sealed class FabricEstimateConfiguration : IEntityTypeConfiguration<FabricEstimate>
{
    public void Configure(EntityTypeBuilder<FabricEstimate> builder)
    {
        builder.ToTable("FabricEstimates");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ResponseJson).HasColumnType("jsonb").IsRequired();

        builder.HasIndex(x => x.DesignRevisionId);
    }
}
