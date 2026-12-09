using Rentura.Domain.Maintenance;

namespace Rentura.Application.Features.Maintenance.Common;

public sealed record MaintenanceQuoteResponse(
    Guid Id,
    Guid TicketId,
    string Vendor,
    decimal Amount,
    string? Notes,
    QuoteStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ApprovedAt);
