using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.Common;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Organizations;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Tenants.UpdateTenant;

internal sealed class UpdateTenantCommandHandler : ICommandHandler<UpdateTenantCommand, TenantResponse>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public UpdateTenantCommandHandler(RenturaDbContext dbContext, ICurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(currentUser);

        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<Result<TenantResponse>> Handle(
        UpdateTenantCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!_currentUser.IsAuthenticated || _currentUser.OrganizationId == Guid.Empty)
        {
            return TenantErrors.Unauthorized;
        }

        PersonName? newName = null;
        if (command.Name is not null)
        {
            var nameResult = PersonName.Create(command.Name);
            if (nameResult.IsFailure)
            {
                return nameResult.Error;
            }

            newName = nameResult.Value;
        }

        MembershipStatus? newStatus = null;
        if (command.Status is not null)
        {
            if (!TryParseAllowedStatus(command.Status, out var parsedStatus))
            {
                return UserErrors.InvalidMembershipStatus;
            }

            newStatus = parsedStatus;
        }

        if (newName is null && !newStatus.HasValue)
        {
            return TenantErrors.NoFieldsToUpdate;
        }

        var organizationId = OrganizationId.From(_currentUser.OrganizationId);
        var tenantUserId = UserId.From(command.TenantId);

        return await TenantViewHelper.UpdateAndBuildResponseAsync(
            _dbContext,
            organizationId,
            tenantUserId,
            newName,
            newStatus,
            cancellationToken);
    }

    private static bool TryParseAllowedStatus(string rawStatus, out MembershipStatus status)
    {
        status = default;
        var normalized = rawStatus.Trim();

        if (string.Equals(normalized, "ACTIVE", StringComparison.Ordinal))
        {
            status = MembershipStatus.Active;
            return true;
        }

        if (string.Equals(normalized, "SUSPENDED", StringComparison.Ordinal))
        {
            status = MembershipStatus.Suspended;
            return true;
        }

        return false;
    }
}
