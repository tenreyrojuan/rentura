using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.Common;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Properties.ListUnits;

internal sealed class ListUnitsQueryHandler
    : IQueryHandler<ListUnitsQuery, IReadOnlyList<UnitListItemResponse>>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public ListUnitsQueryHandler(RenturaDbContext dbContext, ICurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(currentUser);

        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<Result<IReadOnlyList<UnitListItemResponse>>> Handle(
        ListUnitsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var organizationId = OrganizationId.From(_currentUser.OrganizationId);
        var propertyId = PropertyId.From(query.PropertyId);

        var propertyExists = await _dbContext.Properties
            .AsNoTracking()
            .AnyAsync(
                property => property.Id == propertyId && property.OrganizationId == organizationId,
                cancellationToken);

        if (!propertyExists)
        {
            return PropertyErrors.NotFound;
        }

        var unitsQuery = _dbContext.Units
            .AsNoTracking()
            .Where(unit => unit.PropertyId == propertyId);

        if (!query.IncludeInactive)
        {
            unitsQuery = unitsQuery.Where(unit => unit.Status != UnitStatus.Inactive);
        }

        var units = await unitsQuery
            .OrderBy(unit => unit.Number)
            .Select(unit => new UnitListItemResponse(
                unit.Id.Value,
                unit.Number,
                unit.MonthlyRent.Amount,
                unit.Status))
            .ToListAsync(cancellationToken);

        return units;
    }
}
