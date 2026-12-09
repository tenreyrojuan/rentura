using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.Common;
using Rentura.Domain.Common;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Properties.UpdateUnit;

internal sealed class UpdateUnitCommandHandler
    : ICommandHandler<UpdateUnitCommand, UnitListItemResponse>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public UpdateUnitCommandHandler(RenturaDbContext dbContext, ICurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(currentUser);

        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<Result<UnitListItemResponse>> Handle(
        UpdateUnitCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (command.Number is null &&
            !command.MonthlyRent.HasValue &&
            command.Status is null)
        {
            return PropertyErrors.NothingToUpdate;
        }

        var validationResult = ValidateInput(command, out var parsedStatus);
        if (validationResult.IsFailure)
        {
            return validationResult.Error;
        }

        var organizationId = OrganizationId.From(_currentUser.OrganizationId);
        var unitId = UnitId.From(command.UnitId);

        var property = await _dbContext.Properties
            .Include(candidate => candidate.Units)
            .SingleOrDefaultAsync(
                candidate => candidate.OrganizationId == organizationId &&
                             candidate.Units.Any(unit => unit.Id == unitId),
                cancellationToken);

        if (property is null)
        {
            return PropertyErrors.UnitNotFound;
        }

        var hasActiveLeases = false;
        var hasOpenTickets = false;
        if (parsedStatus.HasValue)
        {
            hasActiveLeases = await PropertyRuleHelpers.HasActiveUnitLeasesAsync(
                _dbContext,
                organizationId,
                unitId,
                cancellationToken);
            hasOpenTickets = await PropertyRuleHelpers.HasOpenUnitTicketsAsync(
                _dbContext,
                organizationId,
                unitId,
                cancellationToken);
        }

        Money? updatedRent = null;
        if (command.MonthlyRent.HasValue)
        {
            var existingUnit = property.Units.Single(unit => unit.Id == unitId);
            var rentResult = PropertyRuleHelpers.CreatePositiveRentMoney(
                command.MonthlyRent.Value,
                existingUnit.MonthlyRent.Currency);
            if (rentResult.IsFailure)
            {
                return rentResult.Error;
            }

            updatedRent = rentResult.Value;
        }

        var updateResult = property.UpdateUnit(
            unitId,
            command.Number,
            updatedRent,
            parsedStatus,
            hasActiveLeases,
            hasOpenTickets);

        if (updateResult.IsFailure)
        {
            return updateResult.Error;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return PropertyMapper.ToUnitResponse(updateResult.Value);
    }

    private static Result ValidateInput(UpdateUnitCommand command, out UnitStatus? parsedStatus)
    {
        parsedStatus = null;

        if (command.Number is not null)
        {
            var numberCheck = Unit.ValidateNumber(command.Number);
            if (numberCheck.IsFailure)
            {
                return numberCheck.Error;
            }
        }

        if (command.MonthlyRent.HasValue)
        {
            var rentCheck = PropertyRuleHelpers.CreatePositiveRentMoney(command.MonthlyRent.Value);
            if (rentCheck.IsFailure)
            {
                return rentCheck.Error;
            }
        }

        if (command.Status is not null)
        {
            if (!TryParseMutableUnitStatus(command.Status, out var status))
            {
                return PropertyErrors.CannotAssignOccupiedDirectly;
            }

            parsedStatus = status;
        }

        return Result.Success();
    }

    private static bool TryParseMutableUnitStatus(string rawStatus, out UnitStatus status)
    {
        status = default;
        var normalized = rawStatus.Trim();

        if (string.Equals(normalized, "AVAILABLE", StringComparison.Ordinal))
        {
            status = UnitStatus.Available;
            return true;
        }

        if (string.Equals(normalized, "MAINTENANCE", StringComparison.Ordinal))
        {
            status = UnitStatus.Maintenance;
            return true;
        }

        if (string.Equals(normalized, "INACTIVE", StringComparison.Ordinal))
        {
            status = UnitStatus.Inactive;
            return true;
        }

        return false;
    }
}
