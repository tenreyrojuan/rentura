using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.Common;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Properties.ListProperties;

internal sealed class ListPropertiesQueryHandler
    : IQueryHandler<ListPropertiesQuery, IReadOnlyList<PropertyListItemResponse>>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public ListPropertiesQueryHandler(RenturaDbContext dbContext, ICurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(currentUser);

        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<Result<IReadOnlyList<PropertyListItemResponse>>> Handle(
        ListPropertiesQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var organizationId = OrganizationId.From(_currentUser.OrganizationId);

        var propertiesQuery = _dbContext.Properties
            .AsNoTracking()
            .Where(property => property.OrganizationId == organizationId);

        if (!query.IncludeInactive)
        {
            propertiesQuery = propertiesQuery.Where(property => property.Status == PropertyStatus.Active);
        }

        var properties = await propertiesQuery
            .OrderByDescending(property => property.CreatedAt)
            .Select(property => new PropertyListItemResponse(
                property.Id.Value,
                property.Name,
                property.Address.Street,
                property.Address.City,
                property.Status,
                property.Units.Count(unit => unit.Status != UnitStatus.Inactive),
                property.Units.Count(unit => unit.Status == UnitStatus.Occupied)))
            .ToListAsync(cancellationToken);

        return properties;
    }
}
