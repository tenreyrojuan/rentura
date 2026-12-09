using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Persistence.Converters;

namespace Rentura.Persistence.Configurations.Identity;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");

        builder.HasKey(user => user.Id);

        builder.Property(user => user.Id)
            .ValueGeneratedNever();

        builder.Ignore(user => user.HasPassword);

        builder.Property(user => user.Email)
            .HasConversion<EmailConverter>()
            .HasMaxLength(Email.MaxLength)
            .IsRequired();

        builder.Property(user => user.Name)
            .HasConversion<PersonNameConverter>()
            .HasMaxLength(PersonName.MaxLength)
            .IsRequired();

        builder.Property(user => user.AvatarUrl)
            .HasMaxLength(User.MaxAvatarUrlLength);

        builder.Property(user => user.PasswordHash)
            .HasMaxLength(512);

        builder.Property(user => user.GoogleSubject)
            .HasMaxLength(User.MaxGoogleSubjectLength);

        builder.Property(user => user.CreatedAt)
            .IsRequired();

        builder.Property(user => user.UpdatedAt)
            .IsRequired();

        builder.HasMany(user => user.Memberships)
            .WithOne()
            .HasForeignKey(membership => membership.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(user => user.Memberships)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(user => user.Email)
            .IsUnique();

        builder.HasIndex(user => user.GoogleSubject)
            .IsUnique();
    }
}
