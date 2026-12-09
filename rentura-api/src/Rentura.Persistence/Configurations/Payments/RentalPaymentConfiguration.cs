using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.Domain.Payments;
using Rentura.Persistence.Converters;

namespace Rentura.Persistence.Configurations.Payments;

internal sealed class RentalPaymentConfiguration : IEntityTypeConfiguration<RentalPayment>
{
    private readonly bool _useOwnedTypesForInMemory;

    public RentalPaymentConfiguration()
        : this(useOwnedTypesForInMemory: false)
    {
    }

    public RentalPaymentConfiguration(bool useOwnedTypesForInMemory)
    {
        _useOwnedTypesForInMemory = useOwnedTypesForInMemory;
    }

    public void Configure(EntityTypeBuilder<RentalPayment> builder)
    {
        builder.ToTable("rental_payments");

        builder.HasKey(payment => payment.Id);

        builder.Property(payment => payment.Id)
            .ValueGeneratedNever();

        builder.Property(payment => payment.OrganizationId)
            .IsRequired();

        builder.Property(payment => payment.LeaseId)
            .IsRequired();

        builder.Property(payment => payment.CreatedById)
            .IsRequired();

        builder.Property(payment => payment.Category)
            .HasConversion<UpperSnakeCaseEnumConverter<PaymentCategory>>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(payment => payment.Provider)
            .HasMaxLength(RentalPayment.MaxProviderLength)
            .IsRequired();

        builder.Property(payment => payment.PeriodLabel)
            .HasMaxLength(RentalPayment.MaxPeriodLabelLength)
            .IsRequired();

        builder.Property(payment => payment.Description)
            .HasMaxLength(RentalPayment.MaxDescriptionLength);

        builder.ConfigureMoney(
            payment => payment.Amount,
            "amount",
            "currency",
            _useOwnedTypesForInMemory);

        builder.Property(payment => payment.DueAt)
            .IsRequired();

        builder.Property(payment => payment.PaidAt);

        builder.Property(payment => payment.Reference)
            .HasMaxLength(RentalPayment.MaxReferenceLength);

        builder.Property(payment => payment.Status)
            .HasConversion<UpperSnakeCaseEnumConverter<PaymentStatus>>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(payment => payment.CreatedAt)
            .IsRequired();

        builder.Property(payment => payment.UpdatedAt)
            .IsRequired();

        builder.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(payment => payment.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Lease>()
            .WithMany()
            .HasForeignKey(payment => payment.LeaseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(payment => payment.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(payment => new
        {
            payment.LeaseId,
            payment.Category,
            payment.PeriodLabel,
            payment.Provider,
        }).IsUnique();

        builder.HasIndex(payment => new
        {
            payment.OrganizationId,
            payment.Status,
            payment.DueAt,
        });
    }
}
