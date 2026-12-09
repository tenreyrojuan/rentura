using System.Net;
using Rentura.Application.Abstractions;
using Rentura.Domain.Tenants;

namespace Rentura.Application.Features.Tenants.Common;

internal static class TenantInvitationEmailHelper
{
    public const int InvitationLifetimeDays = 7;
    private const string DefaultClientBaseUrl = "http://localhost:5173";
    private const string InvitationSubject = "Te invitaron a Rentura";

    public static (string RawToken, string TokenHash) GenerateTokenPair(
        IRefreshTokenGenerator tokenGenerator,
        ITokenHasher tokenHasher)
    {
        var rawToken = tokenGenerator.Generate();
        var tokenHash = tokenHasher.Hash(rawToken);
        return (rawToken, tokenHash);
    }

    public static async Task<TenantInvitationDeliveryResponse> SendInvitationAsync(
        IEmailSender emailSender,
        IClientUrlProvider clientUrlProvider,
        TenantInvitation invitation,
        string rawToken,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken)
    {
        var inviteUrl = BuildInviteUrl(clientUrlProvider.GetBaseUrl(), rawToken);
        var recipientName = invitation.Name.Value;
        var recipientEmail = invitation.Email.Value;

        var safeName = WebUtility.HtmlEncode(recipientName);
        var safeInviteUrl = WebUtility.HtmlEncode(inviteUrl);

        var textBody =
            $"Hola {recipientName}, te invitaron a administrar tu alquiler en Rentura. Acepta la invitación: {inviteUrl}";

        var htmlBody =
            "<main style=\"font-family:Arial,sans-serif;color:#101713;max-width:560px;margin:auto;padding:32px\">" +
            "<h1 style=\"color:#123b2e\">Bienvenido a Rentura</h1>" +
            $"<p>Hola {safeName}, te invitaron a consultar tu información de alquiler.</p>" +
            $"<p><a href=\"{safeInviteUrl}\" style=\"display:inline-block;background:#123b2e;color:#fff;padding:12px 18px;border-radius:8px;text-decoration:none\">Aceptar invitación</a></p>" +
            "<p>El enlace vence en 7 días. Si no esperabas esta invitación, puedes ignorar este correo.</p>" +
            "</main>";

        var deliveryResult = await emailSender.SendAsync(
            new EmailMessage(recipientEmail, InvitationSubject, htmlBody, textBody),
            cancellationToken);

        return new TenantInvitationDeliveryResponse(
            TenantInvitationResponse.FromEntity(invitation, utcNow),
            EmailSent: !deliveryResult.IsSimulated,
            InviteUrl: deliveryResult.IsSimulated ? inviteUrl : null);
    }

    private static string BuildInviteUrl(string? clientBaseUrl, string rawToken)
    {
        var baseUrl = string.IsNullOrWhiteSpace(clientBaseUrl)
            ? DefaultClientBaseUrl
            : clientBaseUrl.Trim().TrimEnd('/');

        return $"{baseUrl}/aceptar-invitacion?token={Uri.EscapeDataString(rawToken)}";
    }
}
