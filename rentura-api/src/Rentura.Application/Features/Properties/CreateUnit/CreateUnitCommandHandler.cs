using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.Common;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Properties.CreateUnit;

internal sealed class CreateUnitCommandHandler
    : ICommandHandler<CreateUnitCommand, UnitListItemResponse>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public CreateUnitCommandHandler(RenturaDbContext dbContext, ICurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(currentUser);

        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<Result<UnitListItemResponse>> Handle(
        CreateUnitCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var numberCheck = Unit.ValidateNumber(command.Number);
        if (numberCheck.IsFailure)
        {
            return numberCheck.Error;
        }

        var moneyResult = PropertyRuleHelpers.CreatePositiveRentMoney(command.MonthlyRent);
        if (moneyResult.IsFailure)
        {
            return moneyResult.Error;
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
            return PropertyErrors.ArchivedCannotAddUnits;
        }

        var unitResult = property.AddUnit(numberCheck.Value, moneyResult.Value);
        if (unitResult.IsFailure)
        {
            return unitResult.Error;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return PropertyMapper.ToUnitResponse(unitResult.Value);
    }
}
