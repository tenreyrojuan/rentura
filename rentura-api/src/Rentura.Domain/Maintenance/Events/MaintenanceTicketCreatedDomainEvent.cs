using Rentura.Domain.Identity;
using Rentura.Domain.Organizations;
using Rentura.SharedKernel;

namespace Rentura.Domain.Maintenance.Events;

public sealed record MaintenanceTicketCreatedDomainEvent(
    MaintenanceTicketId TicketId,
    OrganizationId OrganizationId,
    UserId? ReportedById,
    TicketPriority Priority) : IDomainEvent;
