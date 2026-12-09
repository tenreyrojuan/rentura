using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rentura.Domain.Common;
using Rentura.Domain.Organizations;
using Rentura.Persistence.Converters;

namespace Rentura.Persistence.Configurations.Organizations;

internal sealed class OrganizationConfiguration : IEntityTypeConfiguration<Organization>
{
    public void Configure(EntityTypeBuilder<Organization> builder)
    {
        builder.ToTable("organizations");

        builder.HasKey(organization => organization.Id);

        builder.Property(organization => organization.Id)
            .ValueGeneratedNever();

        builder.Property(organization => organization.Name)
            .HasMaxLength(Organization.MaxNameLength)
            .IsRequired();

        builder.Property(organization => organization.Slug)
            .HasConversion<SlugConverter>()
            .HasMaxLength(Slug.MaxLength)
            .IsRequired();

        builder.Property(organization => organization.DefaultLocale)
            .HasConversion<CultureCodeConverter>()
            .HasMaxLength(CultureCode.MaxLength)
            .IsRequired();

        builder.Property(organization => organization.CreatedAt)
            .IsRequired();

        builder.Property(organization => organization.UpdatedAt)
            .IsRequired();

        builder.HasIndex(organization => organization.Slug)
            .IsUnique();
    }
}
