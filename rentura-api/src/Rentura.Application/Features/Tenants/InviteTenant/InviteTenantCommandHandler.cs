using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.Common;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Organizations;
using Rentura.Domain.Tenants;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Tenants.InviteTenant;

internal sealed class InviteTenantCommandHandler
    : ICommandHandler<InviteTenantCommand, TenantInvitationDeliveryResponse>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly IRefreshTokenGenerator _tokenGenerator;
    private readonly ITokenHasher _tokenHasher;
    private readonly IEmailSender _emailSender;
    private readonly IClientUrlProvider _clientUrlProvider;
    private readonly TimeProvider _timeProvider;

    public InviteTenantCommandHandler(
        RenturaDbContext dbContext,
        ICurrentUser currentUser,
        IRefreshTokenGenerator tokenGenerator,
        ITokenHasher tokenHasher,
        IEmailSender emailSender,
        IClientUrlProvider clientUrlProvider,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(currentUser);
        ArgumentNullException.ThrowIfNull(tokenGenerator);
        ArgumentNullException.ThrowIfNull(tokenHasher);
        ArgumentNullException.ThrowIfNull(emailSender);
        ArgumentNullException.ThrowIfNull(clientUrlProvider);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _dbContext = dbContext;
        _currentUser = currentUser;
        _tokenGenerator = tokenGenerator;
        _tokenHasher = tokenHasher;
        _emailSender = emailSender;
        _clientUrlProvider = clientUrlProvider;
        _timeProvider = timeProvider;
    }

    public async Task<Result<TenantInvitationDeliveryResponse>> Handle(
        InviteTenantCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!_currentUser.IsAuthenticated ||
            _currentUser.OrganizationId == Guid.Empty ||
            _currentUser.UserId == Guid.Empty)
        {
            return TenantErrors.Unauthorized;
        }

        var nameResult = PersonName.Create(command.Name);
        if (nameResult.IsFailure)
        {
            return nameResult.Error;
        }

        var emailResult = Email.Create(command.Email);
        if (emailResult.IsFailure)
        {
            return emailResult.Error;
        }

        var organizationId = OrganizationId.From(_currentUser.OrganizationId);
        var invitedById = UserId.From(_currentUser.UserId);
        var utcNow = _timeProvider.GetUtcNow();

        var hasActiveMembership = await (
            from membership in _dbContext.Memberships.AsNoTracking()
            join user in _dbContext.Users.AsNoTracking()
                on membership.UserId equals user.Id
            where membership.OrganizationId == organizationId &&
                  membership.Role == UserRole.Tenant &&
                  membership.Status == MembershipStatus.Active &&
                  user.Email == emailResult.Value
            select membership.Id)
            .AnyAsync(cancellationToken);

        if (hasActiveMembership)
        {
            return TenantErrors.AlreadyActiveTenant;
        }

        var hasActiveInvitation = await _dbContext.TenantInvitations
            .AsNoTracking()
            .AnyAsync(
                invitation =>
                    invitation.OrganizationId == organizationId &&
                    invitation.Email == emailResult.Value &&
                    invitation.Status == InvitationStatus.Pending &&
                    invitation.ExpiresAt > utcNow,
                cancellationToken);

        if (hasActiveInvitation)
        {
            return TenantErrors.ActiveInvitationAlreadyExists;
        }

        var (rawToken, tokenHash) = TenantInvitationEmailHelper.GenerateTokenPair(
            _tokenGenerator,
            _tokenHasher);

        var invitationResult = TenantInvitation.Create(
            organizationId,
            invitedById,
            emailResult.Value,
            nameResult.Value,
            tokenHash,
            utcNow.AddDays(TenantInvitationEmailHelper.InvitationLifetimeDays),
            utcNow);

        if (invitationResult.IsFailure)
        {
            return invitationResult.Error;
        }

        var invitation = invitationResult.Value;
        _dbContext.TenantInvitations.Add(invitation);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await TenantInvitationEmailHelper.SendInvitationAsync(
            _emailSender,
            _clientUrlProvider,
            invitation,
            rawToken,
            utcNow,
            cancellationToken);
    }
}
