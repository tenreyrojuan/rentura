using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.Common;
using Rentura.Domain.Tenants;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Tenants.VerifyTenantInvitation;

internal sealed class VerifyTenantInvitationQueryHandler
    : IQueryHandler<VerifyTenantInvitationQuery, TenantInvitationVerificationResponse>
{
    private const int MaxTokenLength = 200;

    private readonly RenturaDbContext _dbContext;
    private readonly ITokenHasher _tokenHasher;
    private readonly TimeProvider _timeProvider;

    public VerifyTenantInvitationQueryHandler(
        RenturaDbContext dbContext,
        ITokenHasher tokenHasher,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(tokenHasher);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _dbContext = dbContext;
        _tokenHasher = tokenHasher;
        _timeProvider = timeProvider;
    }

    public async Task<Result<TenantInvitationVerificationResponse>> Handle(
        VerifyTenantInvitationQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (string.IsNullOrWhiteSpace(query.Token) || query.Token.Length > MaxTokenLength)
        {
            return TenantErrors.InvalidInvitationToken;
        }

        var tokenHash = _tokenHasher.Hash(query.Token);
        var utcNow = _timeProvider.GetUtcNow();

        var invitation = await _dbContext.TenantInvitations
            .AsNoTracking()
            .SingleOrDefaultAsync(
                candidate => candidate.TokenHash == tokenHash,
                cancellationToken);

        if (invitation is null ||
            invitation.Status != InvitationStatus.Pending ||
            invitation.ExpiresAt <= utcNow)
        {
            return TenantErrors.InvitationNotFoundOrExpired;
        }

        var accountExists = await _dbContext.Users
            .AsNoTracking()
            .AnyAsync(user => user.Email == invitation.Email, cancellationToken);

        return new TenantInvitationVerificationResponse(
            invitation.Id,
            invitation.Email.Value,
            invitation.Name.Value,
            accountExists,
            invitation.ExpiresAt);
    }
}
