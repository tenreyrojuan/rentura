using Rentura.Domain.Identity;
using Rentura.Domain.Organizations;
using Rentura.SharedKernel;

namespace Rentura.Domain.Maintenance.Events;

public sealed record MaintenanceQuoteRejectedDomainEvent(
    MaintenanceTicketId TicketId,
    MaintenanceQuoteId QuoteId,
    OrganizationId OrganizationId,
    UserId RejectedById,
    DateTimeOffset RejectedAt) : IDomainEvent;
