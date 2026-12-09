namespace Rentura.Application.Features.Tenants.Common;

public sealed record TenantInvitationVerificationResponse(
    Guid Id,
    string Email,
    string Name,
    bool AccountExists,
    DateTimeOffset ExpiresAt);
