using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.Common;
using Rentura.Domain.Organizations;
using Rentura.Domain.Tenants;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Tenants.ResendTenantInvitation;

internal sealed class ResendTenantInvitationCommandHandler
    : ICommandHandler<ResendTenantInvitationCommand, TenantInvitationDeliveryResponse>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly IRefreshTokenGenerator _tokenGenerator;
    private readonly ITokenHasher _tokenHasher;
    private readonly IEmailSender _emailSender;
    private readonly IClientUrlProvider _clientUrlProvider;
    private readonly TimeProvider _timeProvider;

    public ResendTenantInvitationCommandHandler(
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
        ResendTenantInvitationCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!_currentUser.IsAuthenticated || _currentUser.OrganizationId == Guid.Empty)
        {
            return TenantErrors.Unauthorized;
        }

        var organizationId = OrganizationId.From(_currentUser.OrganizationId);
        var invitationId = TenantInvitationId.From(command.InvitationId);

        var currentInvitation = await _dbContext.TenantInvitations
            .SingleOrDefaultAsync(
                candidate => candidate.Id == invitationId &&
                             candidate.OrganizationId == organizationId,
                cancellationToken);

        if (currentInvitation is null)
        {
            return TenantInvitationErrors.NotPending;
        }

        var utcNow = _timeProvider.GetUtcNow();
        var (rawToken, tokenHash) = TenantInvitationEmailHelper.GenerateTokenPair(
            _tokenGenerator,
            _tokenHasher);

        var resendResult = currentInvitation.Resend(
            tokenHash,
            utcNow.AddDays(TenantInvitationEmailHelper.InvitationLifetimeDays),
            utcNow);

        if (resendResult.IsFailure)
        {
            return resendResult.Error;
        }

        var reissuedInvitation = resendResult.Value;
        _dbContext.TenantInvitations.Add(reissuedInvitation);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await TenantInvitationEmailHelper.SendInvitationAsync(
            _emailSender,
            _clientUrlProvider,
            reissuedInvitation,
            rawToken,
            utcNow,
            cancellationToken);
    }
}
