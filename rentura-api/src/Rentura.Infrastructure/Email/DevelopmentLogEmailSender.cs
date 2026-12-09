using Microsoft.Extensions.Logging;
using Rentura.Application.Abstractions;

namespace Rentura.Infrastructure.Email;

internal sealed class DevelopmentLogEmailSender : IEmailSender
{
    private readonly ILogger<DevelopmentLogEmailSender> _logger;

    public DevelopmentLogEmailSender(ILogger<DevelopmentLogEmailSender> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    public Task<EmailDeliveryResult> SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        _logger.LogInformation(
            "Envío de correo simulado en desarrollo para {Recipient} con asunto {Subject}",
            message.To,
            message.Subject);

        return Task.FromResult(new EmailDeliveryResult(IsSimulated: true));
    }
}
