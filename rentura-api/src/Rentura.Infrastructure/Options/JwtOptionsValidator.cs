using System.Text;
using Microsoft.Extensions.Options;

namespace Rentura.Infrastructure.Options;

internal sealed class JwtOptionsValidator : IValidateOptions<JwtOptions>
{
    private const int MinimumSigningKeyBytes = 32;

    public ValidateOptionsResult Validate(string? name, JwtOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.SigningKey) ||
            Encoding.UTF8.GetByteCount(options.SigningKey) < MinimumSigningKeyBytes)
        {
            failures.Add(
                $"La clave 'Jwt:SigningKey' es obligatoria y debe tener al menos {MinimumSigningKeyBytes} bytes.");
        }

        if (string.IsNullOrWhiteSpace(options.Issuer))
        {
            failures.Add("La configuración 'Jwt:Issuer' es obligatoria.");
        }

        if (string.IsNullOrWhiteSpace(options.Audience))
        {
            failures.Add("La configuración 'Jwt:Audience' es obligatoria.");
        }

        if (options.AccessTokenMinutes <= 0)
        {
            failures.Add("La configuración 'Jwt:AccessTokenMinutes' debe ser mayor a cero.");
        }

        if (options.RefreshTokenDays <= 0)
        {
            failures.Add("La configuración 'Jwt:RefreshTokenDays' debe ser mayor a cero.");
        }

        return failures.Count > 0
            ? ValidateOptionsResult.Fail(failures)
            : ValidateOptionsResult.Success;
    }
}
