using Rentura.Domain.Organizations;
using Rentura.SharedKernel;

namespace Rentura.Domain.Maintenance.Events;

public sealed record MaintenanceTicketStatusChangedDomainEvent(
    MaintenanceTicketId TicketId,
    OrganizationId OrganizationId,
    TicketStatus PreviousStatus,
    TicketStatus NewStatus) : IDomainEvent;
