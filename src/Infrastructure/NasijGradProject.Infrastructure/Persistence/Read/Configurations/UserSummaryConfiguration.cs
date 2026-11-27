using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Infrastructure.Persistence.Read.Configurations;

public sealed class UserSummaryConfiguration : IEntityTypeConfiguration<UserSummary>
{
    public void Configure(EntityTypeBuilder<UserSummary> builder)
    {
        builder.ToTable("UserSummaries");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(256).IsRequired();
        builder.Property(x => x.PhoneNumber).HasMaxLength(50);
        builder.Property(x => x.AccountStatus).HasConversion<int>();
        builder.Property(x => x.Role).HasConversion<int>();

        builder.Property(x => x.CustomerType).HasConversion<int>();
        builder.Property(x => x.Preferences).HasMaxLength(4000);
        builder.Property(x => x.Specialization).HasMaxLength(150);
        builder.Property(x => x.Bio).HasMaxLength(2000);
        builder.Property(x => x.FactoryName).HasMaxLength(150);
        builder.Property(x => x.Country).HasMaxLength(100);
        builder.Property(x => x.City).HasMaxLength(100);
        builder.Property(x => x.Address).HasMaxLength(300);
        builder.Property(x => x.AdminRole).HasConversion<int>();

        builder.HasIndex(x => x.Email);
        builder.HasIndex(x => x.Role);
    }
}
