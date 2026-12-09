using Microsoft.Extensions.Logging;
using Rentura.Domain.Maintenance.Events;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Maintenance.Events;

internal sealed class MaintenanceTicketCreatedDomainEventHandler
    : IDomainEventHandler<MaintenanceTicketCreatedDomainEvent>
{
    private readonly ILogger<MaintenanceTicketCreatedDomainEventHandler> _logger;

    public MaintenanceTicketCreatedDomainEventHandler(
        ILogger<MaintenanceTicketCreatedDomainEventHandler> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    public Task Handle(
        MaintenanceTicketCreatedDomainEvent domainEvent,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        _logger.LogInformation(
            "Auditoría mantenimiento: ticket creado {TicketId} en organización {OrganizationId} con prioridad {Priority} por usuario {ReportedById}",
            domainEvent.TicketId.Value,
            domainEvent.OrganizationId.Value,
            domainEvent.Priority,
            domainEvent.ReportedById?.Value);

        return Task.CompletedTask;
    }
}
