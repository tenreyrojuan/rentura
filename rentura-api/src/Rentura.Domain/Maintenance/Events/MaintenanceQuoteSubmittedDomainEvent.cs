using Rentura.Domain.Common;
using Rentura.Domain.Organizations;
using Rentura.SharedKernel;

namespace Rentura.Domain.Maintenance.Events;

public sealed record MaintenanceQuoteSubmittedDomainEvent(
    MaintenanceTicketId TicketId,
    MaintenanceQuoteId QuoteId,
    OrganizationId OrganizationId,
    string Vendor,
    Money Amount) : IDomainEvent;
