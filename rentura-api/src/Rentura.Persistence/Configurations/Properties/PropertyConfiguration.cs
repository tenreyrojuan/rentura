using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;
using Rentura.Persistence.Converters;

namespace Rentura.Persistence.Configurations.Properties;

internal sealed class PropertyConfiguration : IEntityTypeConfiguration<Property>
{
    private readonly bool _useOwnedTypesForInMemory;

    public PropertyConfiguration()
        : this(useOwnedTypesForInMemory: false)
    {
    }

    public PropertyConfiguration(bool useOwnedTypesForInMemory)
    {
        _useOwnedTypesForInMemory = useOwnedTypesForInMemory;
    }

    public void Configure(EntityTypeBuilder<Property> builder)
    {
        builder.ToTable("properties");

        builder.HasKey(property => property.Id);

        builder.Property(property => property.Id)
            .ValueGeneratedNever();

        builder.Property(property => property.OrganizationId)
            .IsRequired();

        builder.Property(property => property.Name)
            .HasMaxLength(Property.MaxNameLength)
            .IsRequired();

        builder.ConfigureAddress(property => property.Address, _useOwnedTypesForInMemory);

        builder.Property(property => property.Status)
            .HasConversion<UpperSnakeCaseEnumConverter<PropertyStatus>>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(property => property.CreatedAt)
            .IsRequired();

        builder.Property(property => property.UpdatedAt)
            .IsRequired();

        builder.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(property => property.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(property => property.Units)
            .WithOne()
            .HasForeignKey(unit => unit.PropertyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(property => property.Units)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(property => new { property.OrganizationId, property.Status });
    }
}
