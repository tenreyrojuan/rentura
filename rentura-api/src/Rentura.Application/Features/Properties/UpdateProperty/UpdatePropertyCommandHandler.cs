using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.Common;
using Rentura.Domain.Common;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Properties.UpdateProperty;

internal sealed class UpdatePropertyCommandHandler
    : ICommandHandler<UpdatePropertyCommand, PropertyListItemResponse>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public UpdatePropertyCommandHandler(RenturaDbContext dbContext, ICurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(currentUser);

        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<Result<PropertyListItemResponse>> Handle(
        UpdatePropertyCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (command.Name is null &&
            command.Address is null &&
            command.City is null &&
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
        var propertyId = PropertyId.From(command.PropertyId);

        var property = await _dbContext.Properties
            .Include(candidate => candidate.Units)
            .SingleOrDefaultAsync(
                candidate => candidate.Id == propertyId && candidate.OrganizationId == organizationId,
                cancellationToken);

        if (property is null)
        {
            return PropertyErrors.NotFound;
        }

        if (parsedStatus == PropertyStatus.Inactive)
        {
            var unitIds = property.Units.Select(unit => unit.Id).ToList();
            var hasActiveLeases = await PropertyRuleHelpers.HasActivePropertyLeasesAsync(
                _dbContext,
                organizationId,
                unitIds,
                cancellationToken);

            var archiveResult = property.Archive(hasActiveLeases);
            if (archiveResult.IsFailure)
            {
                return archiveResult.Error;
            }
        }
        else if (parsedStatus == PropertyStatus.Active)
        {
            var activateResult = property.Activate();
            if (activateResult.IsFailure)
            {
                return activateResult.Error;
            }
        }

        if (command.Name is not null || command.Address is not null || command.City is not null)
        {
            Address? updatedAddress = null;
            if (command.Address is not null || command.City is not null)
            {
                var addressResult = Address.Create(
                    command.Address ?? property.Address.Street,
                    command.City ?? property.Address.City);
                if (addressResult.IsFailure)
                {
                    return addressResult.Error;
                }

                updatedAddress = addressResult.Value;
            }

            var detailsResult = property.UpdateDetails(command.Name, updatedAddress);
            if (detailsResult.IsFailure)
            {
                return detailsResult.Error;
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return PropertyMapper.ToResponse(property);
    }

    private static Result ValidateInput(UpdatePropertyCommand command, out PropertyStatus? parsedStatus)
    {
        parsedStatus = null;

        if (command.Name is not null)
        {
            var nameCheck = Property.ValidateName(command.Name);
            if (nameCheck.IsFailure)
            {
                return nameCheck.Error;
            }
        }

        if (command.Address is not null)
        {
            var streetCheck = Address.Create(command.Address, "Ciudad");
            if (streetCheck.IsFailure)
            {
                return streetCheck.Error;
            }
        }

        if (command.City is not null)
        {
            var cityCheck = Address.Create("Dirección", command.City);
            if (cityCheck.IsFailure)
            {
                return cityCheck.Error;
            }
        }

        if (command.Status is not null)
        {
            if (!TryParsePropertyStatus(command.Status, out var status))
            {
                return PropertyErrors.InvalidStatus;
            }

            parsedStatus = status;
        }

        return Result.Success();
    }

    private static bool TryParsePropertyStatus(string rawStatus, out PropertyStatus status)
    {
        status = default;
        var normalized = rawStatus.Trim();

        if (string.Equals(normalized, "ACTIVE", StringComparison.Ordinal))
        {
            status = PropertyStatus.Active;
            return true;
        }

        if (string.Equals(normalized, "INACTIVE", StringComparison.Ordinal))
        {
            status = PropertyStatus.Inactive;
            return true;
        }

        return false;
    }
}
