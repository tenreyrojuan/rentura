using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.Common;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Properties.ArchiveProperty;

internal sealed class ArchivePropertyCommandHandler
    : ICommandHandler<ArchivePropertyCommand, PropertyListItemResponse>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public ArchivePropertyCommandHandler(RenturaDbContext dbContext, ICurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(currentUser);

        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<Result<PropertyListItemResponse>> Handle(
        ArchivePropertyCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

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

        await _dbContext.SaveChangesAsync(cancellationToken);

        return PropertyMapper.ToResponse(property);
    }
}
