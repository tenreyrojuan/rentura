using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Rentura.Application.Abstractions;
using Rentura.Domain.Identity;
using Rentura.Infrastructure.Options;

namespace Rentura.Infrastructure.Security;

internal sealed class JwtAccessTokenIssuer : IAccessTokenIssuer
{
    private readonly JwtOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly JsonWebTokenHandler _tokenHandler;

    public JwtAccessTokenIssuer(IOptions<JwtOptions> options, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _options = options.Value;
        _timeProvider = timeProvider;
        _tokenHandler = new JsonWebTokenHandler();
    }

    public AccessTokenResult Issue(Guid userId, Guid organizationId, UserRole role)
    {
        var utcNow = _timeProvider.GetUtcNow();
        var expiresAtUtc = utcNow.AddMinutes(_options.AccessTokenMinutes);

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = utcNow.UtcDateTime,
            NotBefore = utcNow.UtcDateTime,
            Expires = expiresAtUtc.UtcDateTime,
            SigningCredentials = credentials,
            Claims = new Dictionary<string, object>
            {
                ["sub"] = userId.ToString(),
                ["organization_id"] = organizationId.ToString(),
                ["role"] = MapRoleClaim(role),
                ["jti"] = Guid.NewGuid().ToString(),
            },
        };

        var token = _tokenHandler.CreateToken(tokenDescriptor);
        return new AccessTokenResult(token, expiresAtUtc);
    }

    private static string MapRoleClaim(UserRole role) =>
        role switch
        {
            UserRole.Owner => "OWNER",
            UserRole.Tenant => "TENANT",
            _ => throw new ArgumentOutOfRangeException(nameof(role), role, "Rol de usuario no soportado."),
        };
}
