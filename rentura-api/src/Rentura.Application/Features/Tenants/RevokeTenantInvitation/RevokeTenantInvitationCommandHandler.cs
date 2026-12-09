using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.Common;
using Rentura.Domain.Organizations;
using Rentura.Domain.Tenants;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Tenants.RevokeTenantInvitation;

internal sealed class RevokeTenantInvitationCommandHandler
    : ICommandHandler<RevokeTenantInvitationCommand, RevokeTenantInvitationResponse>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    public RevokeTenantInvitationCommandHandler(
        RenturaDbContext dbContext,
        ICurrentUser currentUser,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(currentUser);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _dbContext = dbContext;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public async Task<Result<RevokeTenantInvitationResponse>> Handle(
        RevokeTenantInvitationCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!_currentUser.IsAuthenticated || _currentUser.OrganizationId == Guid.Empty)
        {
            return TenantErrors.Unauthorized;
        }

        var organizationId = OrganizationId.From(_currentUser.OrganizationId);
        var invitationId = TenantInvitationId.From(command.InvitationId);

        var invitation = await _dbContext.TenantInvitations
            .SingleOrDefaultAsync(
                candidate => candidate.Id == invitationId &&
                             candidate.OrganizationId == organizationId,
                cancellationToken);

        if (invitation is null)
        {
            return TenantInvitationErrors.NotPending;
        }

        var revokeResult = invitation.Revoke(_timeProvider.GetUtcNow());
        if (revokeResult.IsFailure)
        {
            return revokeResult.Error;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return new RevokeTenantInvitationResponse(true);
    }
}
