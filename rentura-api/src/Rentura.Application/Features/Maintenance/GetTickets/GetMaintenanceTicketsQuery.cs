using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Maintenance.Common;

namespace Rentura.Application.Features.Maintenance.GetTickets;

public sealed record GetMaintenanceTicketsQuery : IQuery<MaintenanceTicketsResponse>;
