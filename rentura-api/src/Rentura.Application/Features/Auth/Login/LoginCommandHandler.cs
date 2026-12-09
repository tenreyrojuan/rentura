using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Auth.Common;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Auth.Login;

internal sealed class LoginCommandHandler : ICommandHandler<LoginCommand, AuthSessionResponse>
{
    private readonly RenturaDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAccessTokenIssuer _accessTokenIssuer;
    private readonly IRefreshTokenGenerator _refreshTokenGenerator;
    private readonly ITokenHasher _tokenHasher;
    private readonly TimeProvider _timeProvider;

    public LoginCommandHandler(
        RenturaDbContext dbContext,
        IPasswordHasher passwordHasher,
        IAccessTokenIssuer accessTokenIssuer,
        IRefreshTokenGenerator refreshTokenGenerator,
        ITokenHasher tokenHasher,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(passwordHasher);
        ArgumentNullException.ThrowIfNull(accessTokenIssuer);
        ArgumentNullException.ThrowIfNull(refreshTokenGenerator);
        ArgumentNullException.ThrowIfNull(tokenHasher);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _accessTokenIssuer = accessTokenIssuer;
        _refreshTokenGenerator = refreshTokenGenerator;
        _tokenHasher = tokenHasher;
        _timeProvider = timeProvider;
    }

    public async Task<Result<AuthSessionResponse>> Handle(
        LoginCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.Email) ||
            string.IsNullOrWhiteSpace(command.Password) ||
            !TryParseUserRole(command.Role, out var role))
        {
            return AuthErrors.MissingLoginCredentials;
        }

        var emailResult = Email.Create(command.Email);
        if (emailResult.IsFailure)
        {
            return AuthErrors.InvalidCredentials;
        }

        var user = await _dbContext.Users
            .Include(candidate => candidate.Memberships)
            .SingleOrDefaultAsync(candidate => candidate.Email == emailResult.Value, cancellationToken);

        if (user is null ||
            !user.HasPassword ||
            !_passwordHasher.Verify(user.PasswordHash!, command.Password))
        {
            return AuthErrors.InvalidCredentials;
        }

        var membership = user.FindFirstActiveMembership(role);
        if (membership is null)
        {
            return AuthErrors.RoleNotAllowed;
        }

        var organizationName = await _dbContext.Organizations
            .AsNoTracking()
            .Where(organization => organization.Id == membership.OrganizationId)
            .Select(organization => organization.Name)
            .SingleOrDefaultAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(organizationName))
        {
            return AuthErrors.RoleNotAllowed;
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

        await _dbContext.SaveChangesAsync(cancellationToken);
        return sessionResult;
    }

    private static bool TryParseUserRole(string? rawRole, out UserRole role)
    {
        role = default;
        if (string.IsNullOrWhiteSpace(rawRole))
        {
            return false;
        }

        var normalized = rawRole.Trim();
        if (string.Equals(normalized, "OWNER", StringComparison.Ordinal))
        {
            role = UserRole.Owner;
            return true;
        }

        if (string.Equals(normalized, "TENANT", StringComparison.Ordinal))
        {
            role = UserRole.Tenant;
            return true;
        }

        return false;
    }
}
