using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Maintenance.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Maintenance;
using Rentura.Domain.Organizations;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Maintenance.UpdateTicketStatus;

internal sealed class UpdateMaintenanceTicketStatusCommandHandler
    : ICommandHandler<UpdateMaintenanceTicketStatusCommand, MaintenanceTicketResponse>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public UpdateMaintenanceTicketStatusCommandHandler(
        RenturaDbContext dbContext,
        ICurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(currentUser);

        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<Result<MaintenanceTicketResponse>> Handle(
        UpdateMaintenanceTicketStatusCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!_currentUser.IsAuthenticated || _currentUser.OrganizationId == Guid.Empty)
        {
            return MaintenanceErrors.Unauthorized;
        }

        if (_currentUser.Role != UserRole.Owner)
        {
            return MaintenanceErrors.OwnerRequiredForStatusChange;
        }

        if (!MaintenanceEnumParser.TryParseSnakeCaseUpper<TicketStatus>(command.Status, out var nextStatus) ||
            nextStatus is TicketStatus.Open or TicketStatus.Approved)
        {
            return MaintenanceTicketErrors.StatusNotAllowed;
        }

        if (command.TicketId == Guid.Empty)
        {
            return MaintenanceErrors.TicketNotFound;
        }

        var organizationId = OrganizationId.From(_currentUser.OrganizationId);
        var ticketId = MaintenanceTicketId.From(command.TicketId);

        var ticket = await _dbContext.MaintenanceTickets
            .Include(candidate => candidate.Quotes)
            .SingleOrDefaultAsync(
                candidate => candidate.Id == ticketId && candidate.OrganizationId == organizationId,
                cancellationToken);

        if (ticket is null)
        {
            return MaintenanceErrors.TicketNotFound;
        }

        var statusResult = ticket.ChangeStatus(nextStatus);
        if (statusResult.IsFailure)
        {
            return statusResult.Error;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        var unitInfo = await MaintenanceMapping.FindUnitAsync(
            _dbContext,
            organizationId,
            ticket.UnitId,
            cancellationToken);

        if (unitInfo is null)
        {
            return MaintenanceErrors.TicketNotFound;
        }

        return MaintenanceMapping.ToTicketResponse(ticket, unitInfo);
    }
}
