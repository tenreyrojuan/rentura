using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Maintenance.Common;

namespace Rentura.Application.Features.Maintenance.UpdateTicketStatus;

public sealed record UpdateMaintenanceTicketStatusCommand(
    Guid TicketId,
    string? Status) : ICommand<MaintenanceTicketResponse>;
