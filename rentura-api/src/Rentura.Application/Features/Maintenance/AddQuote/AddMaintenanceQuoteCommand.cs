using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Maintenance.Common;

namespace Rentura.Application.Features.Maintenance.AddQuote;

public sealed record AddMaintenanceQuoteCommand(
    Guid TicketId,
    string? Vendor,
    decimal? Amount,
    string? Notes) : ICommand<MaintenanceQuoteResponse>;
