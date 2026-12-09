using Rentura.Domain.Tenants;

namespace Rentura.Application.Features.Tenants.Common;

public sealed record TenantInvitationResponse(
    Guid Id,
    string Name,
    string Email,
    TenantInvitationState Status,
    DateTimeOffset ExpiresAt,
    DateTimeOffset CreatedAt)
{
    internal static TenantInvitationResponse FromEntity(
        TenantInvitation invitation,
        DateTimeOffset utcNow) =>
        new(
            invitation.Id,
            invitation.Name.Value,
            invitation.Email.Value,
            invitation.ComputeStateAt(utcNow),
            invitation.ExpiresAt,
            invitation.CreatedAt);
}
