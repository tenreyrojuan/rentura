namespace Rentura.Api.Endpoints.Maintenance.Requests;

public sealed record CreateMaintenanceTicketRequest(
    string? UnitId,
    string? Title,
    string? Description,
    string? Category,
    string? Priority);
