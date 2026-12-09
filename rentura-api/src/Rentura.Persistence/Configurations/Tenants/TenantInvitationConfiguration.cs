using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Organizations;
using Rentura.Domain.Tenants;
using Rentura.Persistence.Converters;

namespace Rentura.Persistence.Configurations.Tenants;

internal sealed class TenantInvitationConfiguration : IEntityTypeConfiguration<TenantInvitation>
{
    public void Configure(EntityTypeBuilder<TenantInvitation> builder)
    {
        builder.ToTable("tenant_invitations");

        builder.HasKey(invitation => invitation.Id);

        builder.Property(invitation => invitation.Id)
            .ValueGeneratedNever();

        builder.Property(invitation => invitation.OrganizationId)
            .IsRequired();

        builder.Property(invitation => invitation.InvitedById)
            .IsRequired();

        builder.Property(invitation => invitation.Email)
            .HasConversion<EmailConverter>()
            .HasMaxLength(Email.MaxLength)
            .IsRequired();

        builder.Property(invitation => invitation.Name)
            .HasConversion<PersonNameConverter>()
            .HasMaxLength(PersonName.MaxLength)
            .IsRequired();

        builder.Property(invitation => invitation.TokenHash)
            .HasMaxLength(TenantInvitation.MaxTokenHashLength)
            .IsRequired();

        builder.Property(invitation => invitation.Status)
            .HasConversion<UpperSnakeCaseEnumConverter<InvitationStatus>>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(invitation => invitation.ExpiresAt)
            .IsRequired();

        builder.Property(invitation => invitation.AcceptedAt);

        builder.Property(invitation => invitation.RevokedAt);

        builder.Property(invitation => invitation.CreatedAt)
            .IsRequired();

        builder.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(invitation => invitation.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(invitation => invitation.InvitedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(invitation => invitation.TokenHash)
            .IsUnique();

        builder.HasIndex(invitation => new
        {
            invitation.OrganizationId,
            invitation.Email,
            invitation.Status,
        });

        builder.HasIndex(invitation => invitation.ExpiresAt);
    }
}
