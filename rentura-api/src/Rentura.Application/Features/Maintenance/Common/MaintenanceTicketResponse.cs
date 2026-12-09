using Rentura.Domain.Maintenance;

namespace Rentura.Application.Features.Maintenance.Common;

public sealed record MaintenanceTicketResponse(
    Guid Id,
    string Title,
    string Description,
    MaintenanceCategory Category,
    TicketPriority Priority,
    TicketStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    RequestableUnitResponse Unit,
    IReadOnlyList<MaintenanceQuoteResponse> Quotes);
