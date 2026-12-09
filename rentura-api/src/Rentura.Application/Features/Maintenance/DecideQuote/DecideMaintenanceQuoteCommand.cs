using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Maintenance.Common;

namespace Rentura.Application.Features.Maintenance.DecideQuote;

public sealed record DecideMaintenanceQuoteCommand(
    Guid QuoteId,
    string? Decision) : ICommand<MaintenanceQuoteResponse>;
