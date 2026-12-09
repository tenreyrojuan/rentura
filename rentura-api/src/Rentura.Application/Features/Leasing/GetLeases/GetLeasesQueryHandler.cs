using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Leasing.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Organizations;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Leasing.GetLeases;

internal sealed class GetLeasesQueryHandler : IQueryHandler<GetLeasesQuery, IReadOnlyList<LeaseResponse>>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public GetLeasesQueryHandler(RenturaDbContext dbContext, ICurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(currentUser);

        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<Result<IReadOnlyList<LeaseResponse>>> Handle(
        GetLeasesQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var authCheck = LeasePersistenceHelper.EnsureAuthenticated(_currentUser);
        if (authCheck.IsFailure)
        {
            return authCheck.Error;
        }

        if (_currentUser.Role is not (UserRole.Owner or UserRole.Tenant))
        {
            return LeasingErrors.Forbidden;
        }

        var organizationId = OrganizationId.From(_currentUser.OrganizationId);
        UserId? tenantFilter = _currentUser.Role == UserRole.Tenant
            ? UserId.From(_currentUser.UserId)
            : null;

        var leases = await LeasePersistenceHelper.QueryLeasesAsync(
            _dbContext,
            organizationId,
            tenantFilter,
            leaseId: null,
            cancellationToken);

        return Result.Success(leases);
    }
}
