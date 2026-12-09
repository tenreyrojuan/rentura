using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rentura.Domain.Identity;
using Rentura.Domain.Maintenance;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;
using Rentura.Persistence.Converters;

namespace Rentura.Persistence.Configurations.Maintenance;

internal sealed class MaintenanceTicketConfiguration : IEntityTypeConfiguration<MaintenanceTicket>
{
    public void Configure(EntityTypeBuilder<MaintenanceTicket> builder)
    {
        builder.ToTable("maintenance_tickets");

        builder.HasKey(ticket => ticket.Id);

        builder.Property(ticket => ticket.Id)
            .ValueGeneratedNever();

        builder.Property(ticket => ticket.OrganizationId)
            .IsRequired();

        builder.Property(ticket => ticket.UnitId)
            .IsRequired();

        builder.Property(ticket => ticket.ReportedById);

        builder.Property(ticket => ticket.Title)
            .HasMaxLength(MaintenanceTicket.MaxTitleLength)
            .IsRequired();

        builder.Property(ticket => ticket.Description)
            .HasMaxLength(MaintenanceTicket.MaxDescriptionLength)
            .IsRequired();

        builder.Property(ticket => ticket.Category)
            .HasConversion<UpperSnakeCaseEnumConverter<MaintenanceCategory>>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(ticket => ticket.Priority)
            .HasConversion<UpperSnakeCaseEnumConverter<TicketPriority>>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(ticket => ticket.Status)
            .HasConversion<UpperSnakeCaseEnumConverter<TicketStatus>>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(ticket => ticket.CreatedAt)
            .IsRequired();

        builder.Property(ticket => ticket.UpdatedAt)
            .IsRequired();

        builder.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(ticket => ticket.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Unit>()
            .WithMany()
            .HasForeignKey(ticket => ticket.UnitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(ticket => ticket.ReportedById)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(ticket => ticket.Quotes)
            .WithOne()
            .HasForeignKey(quote => quote.TicketId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(ticket => ticket.Quotes)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(ticket => new { ticket.OrganizationId, ticket.Status });

        builder.HasIndex(ticket => new { ticket.ReportedById, ticket.CreatedAt });
    }
}
