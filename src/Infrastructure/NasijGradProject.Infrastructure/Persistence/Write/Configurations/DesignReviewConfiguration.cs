using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Infrastructure.Persistence.Write.Configurations;

public sealed class DesignReviewConfiguration : IEntityTypeConfiguration<DesignReview>
{
    public void Configure(EntityTypeBuilder<DesignReview> builder)
    {
        builder.ToTable("DesignReviews");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ReviewType).HasConversion<int>();
        builder.Property(x => x.Decision).HasConversion<int>();
        builder.Property(x => x.Comments).HasMaxLength(2000);
        builder.Property(x => x.RequestedChanges).HasMaxLength(2000);

        builder.HasIndex(x => x.DesignId);

        builder.HasOne(x => x.Design)
            .WithMany(x => x.Reviews)
            .HasForeignKey(x => x.DesignId)
            // Reviews are the audit trail of design decisions; deleting a design must
            // not silently remove that history (kept in sync with DesignConfiguration).
            .OnDelete(DeleteBehavior.Restrict);
    }
}
