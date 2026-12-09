using System.Text.Json.Serialization;

namespace Rentura.Application.Features.Tenants.Common;

public sealed record TenantInvitationDeliveryResponse(
    TenantInvitationResponse Invitation,
    bool EmailSent,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? InviteUrl = null);
