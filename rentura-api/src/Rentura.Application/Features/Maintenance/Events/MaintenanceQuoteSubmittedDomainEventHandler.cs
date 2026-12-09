using Microsoft.Extensions.Logging;
using Rentura.Domain.Maintenance.Events;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Maintenance.Events;

internal sealed class MaintenanceQuoteSubmittedDomainEventHandler
    : IDomainEventHandler<MaintenanceQuoteSubmittedDomainEvent>
{
    private readonly ILogger<MaintenanceQuoteSubmittedDomainEventHandler> _logger;

    public MaintenanceQuoteSubmittedDomainEventHandler(
        ILogger<MaintenanceQuoteSubmittedDomainEventHandler> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    public Task Handle(
        MaintenanceQuoteSubmittedDomainEvent domainEvent,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        _logger.LogInformation(
            "Auditoría mantenimiento: presupuesto {QuoteId} registrado para ticket {TicketId} en organización {OrganizationId} por {Amount} {Currency}",
            domainEvent.QuoteId.Value,
            domainEvent.TicketId.Value,
            domainEvent.OrganizationId.Value,
            domainEvent.Amount.Amount,
            domainEvent.Amount.Currency.Code);

        return Task.CompletedTask;
    }
}
