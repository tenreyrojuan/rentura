using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.Common;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Properties.GetProperty;

internal sealed class GetPropertyQueryHandler
    : IQueryHandler<GetPropertyQuery, PropertyListItemResponse>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public GetPropertyQueryHandler(RenturaDbContext dbContext, ICurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(currentUser);

        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<Result<PropertyListItemResponse>> Handle(
        GetPropertyQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var organizationId = OrganizationId.From(_currentUser.OrganizationId);
        var propertyId = PropertyId.From(query.PropertyId);

        var property = await _dbContext.Properties
            .AsNoTracking()
            .Where(candidate => candidate.Id == propertyId && candidate.OrganizationId == organizationId)
            .Select(candidate => new PropertyListItemResponse(
                candidate.Id.Value,
                candidate.Name,
                candidate.Address.Street,
                candidate.Address.City,
                candidate.Status,
                candidate.Units.Count(unit => unit.Status != UnitStatus.Inactive),
                candidate.Units.Count(unit => unit.Status == UnitStatus.Occupied)))
            .SingleOrDefaultAsync(cancellationToken);

        return property is not null
            ? property
            : PropertyErrors.NotFound;
    }
}
