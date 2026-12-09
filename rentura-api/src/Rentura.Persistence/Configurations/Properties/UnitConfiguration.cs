using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rentura.Domain.Properties;
using Rentura.Persistence.Converters;

namespace Rentura.Persistence.Configurations.Properties;

internal sealed class UnitConfiguration : IEntityTypeConfiguration<Unit>
{
    private readonly bool _useOwnedTypesForInMemory;

    public UnitConfiguration()
        : this(useOwnedTypesForInMemory: false)
    {
    }

    public UnitConfiguration(bool useOwnedTypesForInMemory)
    {
        _useOwnedTypesForInMemory = useOwnedTypesForInMemory;
    }

    public void Configure(EntityTypeBuilder<Unit> builder)
    {
        builder.ToTable("units");

        builder.HasKey(unit => unit.Id);

        builder.Property(unit => unit.Id)
            .ValueGeneratedNever();

        builder.Property(unit => unit.PropertyId)
            .IsRequired();

        builder.Property(unit => unit.Number)
            .HasMaxLength(Unit.MaxNumberLength)
            .IsRequired();

        builder.ConfigureMoney(
            unit => unit.MonthlyRent,
            "monthly_rent",
            "monthly_rent_currency",
            _useOwnedTypesForInMemory);

        builder.Property(unit => unit.Status)
            .HasConversion<UpperSnakeCaseEnumConverter<UnitStatus>>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasIndex(unit => new { unit.PropertyId, unit.Number })
            .IsUnique();
    }
}
