using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Maintenance.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Maintenance;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Maintenance.CreateTicket;

internal sealed class CreateMaintenanceTicketCommandHandler
    : ICommandHandler<CreateMaintenanceTicketCommand, MaintenanceTicketResponse>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public CreateMaintenanceTicketCommandHandler(RenturaDbContext dbContext, ICurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(currentUser);

        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<Result<MaintenanceTicketResponse>> Handle(
        CreateMaintenanceTicketCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!_currentUser.IsAuthenticated ||
            _currentUser.OrganizationId == Guid.Empty ||
            _currentUser.UserId == Guid.Empty ||
            _currentUser.Role is not (UserRole.Owner or UserRole.Tenant))
        {
            return MaintenanceErrors.Unauthorized;
        }

        if (!TryValidateInput(
                command,
                out var unitGuid,
                out var normalizedTitle,
                out var normalizedDescription,
                out var category,
                out var priority))
        {
            return MaintenanceErrors.InvalidTicketInput;
        }

        var organizationId = OrganizationId.From(_currentUser.OrganizationId);
        var userId = UserId.From(_currentUser.UserId);
        var unitId = UnitId.From(unitGuid);

        var unitInfo = await MaintenanceMapping.FindUnitAsync(
            _dbContext,
            organizationId,
            unitId,
            cancellationToken);

        if (unitInfo is null)
        {
            return MaintenanceErrors.UnitAccessForbidden;
        }

        if (_currentUser.Role == UserRole.Tenant)
        {
            var hasActiveLease = await _dbContext.Leases
                .AsNoTracking()
                .AnyAsync(
                    lease =>
                        lease.OrganizationId == organizationId &&
                        lease.UnitId == unitId &&
                        lease.TenantId == userId &&
                        lease.Status == LeaseStatus.Active,
                    cancellationToken);

            if (!hasActiveLease)
            {
                return MaintenanceErrors.UnitAccessForbidden;
            }
        }

        var ticketResult = MaintenanceTicket.Create(
            organizationId,
            unitId,
            userId,
            normalizedTitle,
            normalizedDescription,
            category,
            priority);

        if (ticketResult.IsFailure)
        {
            return ticketResult.Error;
        }

        var ticket = ticketResult.Value;
        _dbContext.MaintenanceTickets.Add(ticket);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MaintenanceMapping.ToTicketResponse(ticket, unitInfo);
    }

    private static bool TryValidateInput(
        CreateMaintenanceTicketCommand command,
        out Guid unitGuid,
        out string normalizedTitle,
        out string normalizedDescription,
        out MaintenanceCategory category,
        out TicketPriority priority)
    {
        unitGuid = Guid.Empty;
        normalizedTitle = string.Empty;
        normalizedDescription = string.Empty;
        category = MaintenanceCategory.Other;
        priority = TicketPriority.Normal;

        if (!Guid.TryParse(command.UnitId, out unitGuid) || unitGuid == Guid.Empty)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(command.Title) ||
            string.IsNullOrWhiteSpace(command.Description))
        {
            return false;
        }

        normalizedTitle = command.Title.Trim();
        normalizedDescription = command.Description.Trim();

        if (normalizedTitle.Length > MaintenanceTicket.MaxTitleLength ||
            normalizedDescription.Length > MaintenanceTicket.MaxDescriptionLength)
        {
            return false;
        }

        if (command.Category is not null &&
            !MaintenanceEnumParser.TryParseSnakeCaseUpper(command.Category, out category))
        {
            return false;
        }

        if (command.Priority is not null &&
            !MaintenanceEnumParser.TryParseSnakeCaseUpper(command.Priority, out priority))
        {
            return false;
        }

        return true;
    }
}
