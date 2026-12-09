using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Auth.Common;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Auth.RefreshSession;

internal sealed class RefreshSessionCommandHandler
    : ICommandHandler<RefreshSessionCommand, AuthSessionResponse>
{
    private readonly RenturaDbContext _dbContext;
    private readonly IAccessTokenIssuer _accessTokenIssuer;
    private readonly IRefreshTokenGenerator _refreshTokenGenerator;
    private readonly ITokenHasher _tokenHasher;
    private readonly TimeProvider _timeProvider;

    public RefreshSessionCommandHandler(
        RenturaDbContext dbContext,
        IAccessTokenIssuer accessTokenIssuer,
        IRefreshTokenGenerator refreshTokenGenerator,
        ITokenHasher tokenHasher,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(accessTokenIssuer);
        ArgumentNullException.ThrowIfNull(refreshTokenGenerator);
        ArgumentNullException.ThrowIfNull(tokenHasher);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _dbContext = dbContext;
        _accessTokenIssuer = accessTokenIssuer;
        _refreshTokenGenerator = refreshTokenGenerator;
        _tokenHasher = tokenHasher;
        _timeProvider = timeProvider;
    }

    public async Task<Result<AuthSessionResponse>> Handle(
        RefreshSessionCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.RefreshToken))
        {
            return AuthErrors.MissingRefreshToken;
        }

        var tokenHash = _tokenHasher.Hash(command.RefreshToken);
        var utcNow = _timeProvider.GetUtcNow();

        var storedToken = await _dbContext.RefreshTokens
            .SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);

        if (storedToken is null || !storedToken.IsActiveAt(utcNow))
        {
            return AuthErrors.SessionExpired;
        }

        var user = await _dbContext.Users
            .Include(candidate => candidate.Memberships)
            .SingleOrDefaultAsync(candidate => candidate.Id == storedToken.UserId, cancellationToken);

        var membership = user?.FindActiveMembership(storedToken.OrganizationId, storedToken.Role);
        if (user is null || membership is null)
        {
            return AuthErrors.NoActiveOrganization;
        }

        var organizationName = await _dbContext.Organizations
            .AsNoTracking()
            .Where(organization => organization.Id == membership.OrganizationId)
            .Select(organization => organization.Name)
            .SingleOrDefaultAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(organizationName))
        {
            return AuthErrors.NoActiveOrganization;
        }

        var sessionResult = AuthSessionHelper.StageSession(
            _dbContext,
            _accessTokenIssuer,
            _refreshTokenGenerator,
            _tokenHasher,
            _timeProvider,
            user,
            membership,
            organizationName);

        if (sessionResult.IsFailure)
        {
            return sessionResult.Error;
        }

        if (_dbContext.Database.IsRelational())
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            var updatedRows = await _dbContext.RefreshTokens
                .Where(token =>
                    token.Id == storedToken.Id &&
                    token.RevokedAt == null &&
                    token.ExpiresAt > utcNow)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(token => token.RevokedAt, utcNow),
                    cancellationToken);

            if (updatedRows != 1)
            {
                return AuthErrors.SessionAlreadyRefreshedOrClosed;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return sessionResult;
        }

        var revokeResult = storedToken.Revoke(utcNow);
        if (revokeResult.IsFailure)
        {
            return AuthErrors.SessionAlreadyRefreshedOrClosed;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return sessionResult;
    }
}
