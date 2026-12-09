using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rentura.Domain.Identity;
using Rentura.Domain.Maintenance;
using Rentura.Persistence.Converters;

namespace Rentura.Persistence.Configurations.Maintenance;

internal sealed class MaintenanceQuoteConfiguration : IEntityTypeConfiguration<MaintenanceQuote>
{
    private readonly bool _useOwnedTypesForInMemory;

    public MaintenanceQuoteConfiguration()
        : this(useOwnedTypesForInMemory: false)
    {
    }

    public MaintenanceQuoteConfiguration(bool useOwnedTypesForInMemory)
    {
        _useOwnedTypesForInMemory = useOwnedTypesForInMemory;
    }

    public void Configure(EntityTypeBuilder<MaintenanceQuote> builder)
    {
        builder.ToTable("maintenance_quotes");

        builder.HasKey(quote => quote.Id);

        builder.Property(quote => quote.Id)
            .ValueGeneratedNever();

        builder.Property(quote => quote.TicketId)
            .IsRequired();

        builder.Property(quote => quote.Vendor)
            .HasMaxLength(MaintenanceQuote.MaxVendorLength)
            .IsRequired();

        builder.ConfigureMoney(
            quote => quote.Amount,
            "amount",
            "currency",
            _useOwnedTypesForInMemory);

        builder.Property(quote => quote.Notes)
            .HasMaxLength(MaintenanceQuote.MaxNotesLength);

        builder.Property(quote => quote.Status)
            .HasConversion<UpperSnakeCaseEnumConverter<QuoteStatus>>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(quote => quote.ApprovedAt);

        builder.Property(quote => quote.ApprovedById);

        builder.Property(quote => quote.CreatedAt)
            .IsRequired();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(quote => quote.ApprovedById)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
