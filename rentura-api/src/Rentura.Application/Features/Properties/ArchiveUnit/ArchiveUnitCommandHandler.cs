using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.Common;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Properties.ArchiveUnit;

internal sealed class ArchiveUnitCommandHandler
    : ICommandHandler<ArchiveUnitCommand, UnitListItemResponse>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public ArchiveUnitCommandHandler(RenturaDbContext dbContext, ICurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(currentUser);

        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<Result<UnitListItemResponse>> Handle(
        ArchiveUnitCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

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

        var hasActiveLeases = await PropertyRuleHelpers.HasActiveUnitLeasesAsync(
            _dbContext,
            organizationId,
            unitId,
            cancellationToken);

        var hasOpenTickets = await PropertyRuleHelpers.HasOpenUnitTicketsAsync(
            _dbContext,
            organizationId,
            unitId,
            cancellationToken);

        var archiveResult = property.ArchiveUnit(unitId, hasActiveLeases, hasOpenTickets);
        if (archiveResult.IsFailure)
        {
            return archiveResult.Error;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return PropertyMapper.ToUnitResponse(archiveResult.Value);
    }
}
