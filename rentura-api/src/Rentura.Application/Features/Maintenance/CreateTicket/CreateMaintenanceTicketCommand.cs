using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Maintenance.Common;

namespace Rentura.Application.Features.Maintenance.CreateTicket;

public sealed record CreateMaintenanceTicketCommand(
    string? UnitId,
    string? Title,
    string? Description,
    string? Category,
    string? Priority) : ICommand<MaintenanceTicketResponse>;
