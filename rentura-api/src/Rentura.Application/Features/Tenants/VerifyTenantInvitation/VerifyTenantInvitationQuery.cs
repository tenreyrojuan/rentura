using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.Common;

namespace Rentura.Application.Features.Tenants.VerifyTenantInvitation;

public sealed record VerifyTenantInvitationQuery(
    string? Token) : IQuery<TenantInvitationVerificationResponse>;
