using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rentura.Domain.Identity;
using Rentura.Domain.Organizations;
using Rentura.Persistence.Converters;

namespace Rentura.Persistence.Configurations.Identity;

internal sealed class MembershipConfiguration : IEntityTypeConfiguration<Membership>
{
    public void Configure(EntityTypeBuilder<Membership> builder)
    {
        builder.ToTable("memberships");

        builder.HasKey(membership => membership.Id);

        builder.Property(membership => membership.Id)
            .ValueGeneratedNever();

        builder.Property(membership => membership.OrganizationId)
            .IsRequired();

        builder.Property(membership => membership.UserId)
            .IsRequired();

        builder.Property(membership => membership.Role)
            .HasConversion<UpperSnakeCaseEnumConverter<UserRole>>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(membership => membership.Status)
            .HasConversion<UpperSnakeCaseEnumConverter<MembershipStatus>>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(membership => membership.CreatedAt)
            .IsRequired();

        builder.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(membership => membership.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(membership => new { membership.OrganizationId, membership.UserId })
            .IsUnique();

        builder.HasIndex(membership => membership.UserId);
    }
}
