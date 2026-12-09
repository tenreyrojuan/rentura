using Microsoft.Extensions.Logging;
using Rentura.Domain.Maintenance.Events;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Maintenance.Events;

internal sealed class MaintenanceQuoteApprovedDomainEventHandler
    : IDomainEventHandler<MaintenanceQuoteApprovedDomainEvent>
{
    private readonly ILogger<MaintenanceQuoteApprovedDomainEventHandler> _logger;

    public MaintenanceQuoteApprovedDomainEventHandler(
        ILogger<MaintenanceQuoteApprovedDomainEventHandler> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    public Task Handle(
        MaintenanceQuoteApprovedDomainEvent domainEvent,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        _logger.LogInformation(
            "Auditoría mantenimiento: presupuesto {QuoteId} de ticket {TicketId} aprobado en organización {OrganizationId} por usuario {ApprovedById} en {ApprovedAt}",
            domainEvent.QuoteId.Value,
            domainEvent.TicketId.Value,
            domainEvent.OrganizationId.Value,
            domainEvent.ApprovedById.Value,
            domainEvent.ApprovedAt);

        return Task.CompletedTask;
    }
}
