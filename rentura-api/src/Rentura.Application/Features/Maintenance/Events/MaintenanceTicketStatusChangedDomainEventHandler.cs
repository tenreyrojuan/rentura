using Microsoft.Extensions.Logging;
using Rentura.Domain.Maintenance.Events;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Maintenance.Events;

internal sealed class MaintenanceTicketStatusChangedDomainEventHandler
    : IDomainEventHandler<MaintenanceTicketStatusChangedDomainEvent>
{
    private readonly ILogger<MaintenanceTicketStatusChangedDomainEventHandler> _logger;

    public MaintenanceTicketStatusChangedDomainEventHandler(
        ILogger<MaintenanceTicketStatusChangedDomainEventHandler> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    public Task Handle(
        MaintenanceTicketStatusChangedDomainEvent domainEvent,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        _logger.LogInformation(
            "Auditoría mantenimiento: ticket {TicketId} en organización {OrganizationId} cambió de estado {PreviousStatus} a {NewStatus}",
            domainEvent.TicketId.Value,
            domainEvent.OrganizationId.Value,
            domainEvent.PreviousStatus,
            domainEvent.NewStatus);

        return Task.CompletedTask;
    }
}
