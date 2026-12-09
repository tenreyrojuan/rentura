using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Organizations;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Tenants.SuspendTenant;

internal sealed class SuspendTenantCommandHandler : ICommandHandler<SuspendTenantCommand, TenantResponse>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public SuspendTenantCommandHandler(RenturaDbContext dbContext, ICurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(currentUser);

        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<Result<TenantResponse>> Handle(
        SuspendTenantCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!_currentUser.IsAuthenticated || _currentUser.OrganizationId == Guid.Empty)
        {
            return TenantErrors.Unauthorized;
        }

        var organizationId = OrganizationId.From(_currentUser.OrganizationId);
        var tenantUserId = UserId.From(command.TenantId);

        return await TenantViewHelper.UpdateAndBuildResponseAsync(
            _dbContext,
            organizationId,
            tenantUserId,
            newName: null,
            MembershipStatus.Suspended,
            cancellationToken);
    }
}
