using Rentura.Domain.Identity;
using Rentura.Domain.Organizations;
using Rentura.SharedKernel;

namespace Rentura.Domain.Maintenance.Events;

public sealed record MaintenanceQuoteApprovedDomainEvent(
    MaintenanceTicketId TicketId,
    MaintenanceQuoteId QuoteId,
    OrganizationId OrganizationId,
    UserId ApprovedById,
    DateTimeOffset ApprovedAt) : IDomainEvent;
