namespace Rentura.Application.Features.Maintenance.Common;

public sealed record MaintenanceTicketsResponse(
    IReadOnlyList<MaintenanceTicketResponse> Tickets,
    IReadOnlyList<RequestableUnitResponse> RequestableUnits);
