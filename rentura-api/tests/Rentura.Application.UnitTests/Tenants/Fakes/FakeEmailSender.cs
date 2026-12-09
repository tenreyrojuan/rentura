using Rentura.Application.Abstractions;

namespace Rentura.Application.UnitTests.Tenants.Fakes;

internal sealed class FakeEmailSender : IEmailSender
{
    private readonly List<EmailMessage> _sentMessages = [];
    private readonly bool _isSimulated;

    public FakeEmailSender(bool isSimulated = false)
    {
        _isSimulated = isSimulated;
    }

    public IReadOnlyList<EmailMessage> SentMessages => _sentMessages;

    public Task<EmailDeliveryResult> SendAsync(
        EmailMessage message,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        _sentMessages.Add(message);
        return Task.FromResult(new EmailDeliveryResult(_isSimulated));
    }
}
