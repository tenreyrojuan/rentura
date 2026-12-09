using Microsoft.Extensions.Logging;
using Rentura.Domain.Maintenance.Events;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Maintenance.Events;

internal sealed class MaintenanceQuoteRejectedDomainEventHandler
    : IDomainEventHandler<MaintenanceQuoteRejectedDomainEvent>
{
    private readonly ILogger<MaintenanceQuoteRejectedDomainEventHandler> _logger;

    public MaintenanceQuoteRejectedDomainEventHandler(
        ILogger<MaintenanceQuoteRejectedDomainEventHandler> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    public Task Handle(
        MaintenanceQuoteRejectedDomainEvent domainEvent,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        _logger.LogInformation(
            "Auditoría mantenimiento: presupuesto {QuoteId} de ticket {TicketId} rechazado en organización {OrganizationId} por usuario {RejectedById} en {RejectedAt}",
            domainEvent.QuoteId.Value,
            domainEvent.TicketId.Value,
            domainEvent.OrganizationId.Value,
            domainEvent.RejectedById.Value,
            domainEvent.RejectedAt);

        return Task.CompletedTask;
    }
}
