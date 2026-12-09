using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Auth.Common;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Auth.Logout;

internal sealed class LogoutCommandHandler : ICommandHandler<LogoutCommand, LogoutResponse>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ITokenHasher _tokenHasher;
    private readonly TimeProvider _timeProvider;

    public LogoutCommandHandler(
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

    public async Task<Result<LogoutResponse>> Handle(
        LogoutCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.RefreshToken))
        {
            return new LogoutResponse(true);
        }

        var tokenHash = _tokenHasher.Hash(command.RefreshToken);
        var utcNow = _timeProvider.GetUtcNow();

        if (_dbContext.Database.IsRelational())
        {
            await _dbContext.RefreshTokens
                .Where(token => token.TokenHash == tokenHash && token.RevokedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(token => token.RevokedAt, utcNow),
                    cancellationToken);

            return new LogoutResponse(true);
        }

        var storedToken = await _dbContext.RefreshTokens
            .SingleOrDefaultAsync(
                token => token.TokenHash == tokenHash && token.RevokedAt == null,
                cancellationToken);

        if (storedToken is not null)
        {
            storedToken.Revoke(utcNow);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return new LogoutResponse(true);
    }
}
