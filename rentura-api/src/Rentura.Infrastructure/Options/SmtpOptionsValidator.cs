using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Rentura.Infrastructure.Options;

internal sealed class SmtpOptionsValidator : IValidateOptions<SmtpOptions>
{
    private readonly IHostEnvironment _environment;

    public SmtpOptionsValidator(IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(environment);
        _environment = environment;
    }

    public ValidateOptionsResult Validate(string? name, SmtpOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var failures = new List<string>();
        var hasHost = !string.IsNullOrWhiteSpace(options.Host);

        if (!_environment.IsDevelopment() && !hasHost)
        {
            failures.Add("La configuración 'Smtp:Host' es obligatoria fuera del entorno Development.");
        }

        if (hasHost)
        {
            if (options.Port is <= 0 or > 65535)
            {
                failures.Add("La configuración 'Smtp:Port' debe estar entre 1 y 65535.");
            }

            if (string.IsNullOrWhiteSpace(options.From))
            {
                failures.Add("La configuración 'Smtp:From' es obligatoria cuando SMTP está habilitado.");
            }
        }

        return failures.Count > 0
            ? ValidateOptionsResult.Fail(failures)
            : ValidateOptionsResult.Success;
    }
}
