using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;
using Rentura.Persistence.Converters;

namespace Rentura.Persistence.Configurations.Leasing;

internal sealed class LeaseConfiguration : IEntityTypeConfiguration<Lease>
{
    private readonly bool _useOwnedTypesForInMemory;

    public LeaseConfiguration()
        : this(useOwnedTypesForInMemory: false)
    {
    }

    public LeaseConfiguration(bool useOwnedTypesForInMemory)
    {
        _useOwnedTypesForInMemory = useOwnedTypesForInMemory;
    }

    public void Configure(EntityTypeBuilder<Lease> builder)
    {
        builder.ToTable("leases");

        builder.HasKey(lease => lease.Id);

        builder.Property(lease => lease.Id)
            .ValueGeneratedNever();

        builder.Ignore(lease => lease.Currency);

        builder.Property(lease => lease.OrganizationId)
            .IsRequired();

        builder.Property(lease => lease.UnitId)
            .IsRequired();

        builder.Property(lease => lease.TenantId)
            .IsRequired();

        builder.Property(lease => lease.StartsAt)
            .IsRequired();

        builder.Property(lease => lease.EndsAt)
            .IsRequired();

        builder.ConfigureMoney(
            lease => lease.MonthlyRent,
            "monthly_rent",
            "currency",
            _useOwnedTypesForInMemory);

        builder.ConfigureMoney(
            lease => lease.Deposit,
            "deposit",
            "deposit_currency",
            _useOwnedTypesForInMemory);

        builder.Property(lease => lease.DueDay)
            .IsRequired();

        builder.Property(lease => lease.AdjustmentIndex)
            .HasConversion<UpperSnakeCaseEnumConverter<AdjustmentIndex>>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(lease => lease.AdjustmentFrequencyMonths);

        builder.Property(lease => lease.RoundingRule)
            .HasConversion<UpperSnakeCaseEnumConverter<RoundingRule>>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(lease => lease.Status)
            .HasConversion<UpperSnakeCaseEnumConverter<LeaseStatus>>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(lease => lease.CreatedAt)
            .IsRequired();

        builder.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(lease => lease.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Unit>()
            .WithMany()
            .HasForeignKey(lease => lease.UnitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(lease => lease.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(lease => new { lease.OrganizationId, lease.Status });
    }
}
