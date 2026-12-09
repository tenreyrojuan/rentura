using Rentura.Application.Abstractions;
using Rentura.Domain.Identity;
using Rentura.Domain.Organizations;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Auth.Common;

internal static class AuthSessionHelper
{
    public const int RefreshTokenLifetimeDays = 30;

    public static Result<AuthSessionResponse> StageSession(
        RenturaDbContext dbContext,
        IAccessTokenIssuer accessTokenIssuer,
        IRefreshTokenGenerator refreshTokenGenerator,
        ITokenHasher tokenHasher,
        TimeProvider timeProvider,
        User user,
        Membership membership,
        string organizationName)
    {
        var accessToken = accessTokenIssuer.Issue(user.Id, membership.OrganizationId, membership.Role);
        var plainRefreshToken = refreshTokenGenerator.Generate();
        var refreshTokenHash = tokenHasher.Hash(plainRefreshToken);

        var utcNow = timeProvider.GetUtcNow();
        var expiresAt = utcNow.AddDays(RefreshTokenLifetimeDays);

        var refreshTokenResult = RefreshToken.Create(
            refreshTokenHash,
            user.Id,
            OrganizationId.From(membership.OrganizationId),
            membership.Role,
            expiresAt,
            utcNow);

        if (refreshTokenResult.IsFailure)
        {
            return refreshTokenResult.Error;
        }

        dbContext.RefreshTokens.Add(refreshTokenResult.Value);

        return new AuthSessionResponse(
            accessToken.Token,
            plainRefreshToken,
            new AuthUserResponse(
                user.Id,
                user.Email.Value,
                user.Name.Value,
                membership.Role,
                membership.OrganizationId,
                organizationName));
    }
}
