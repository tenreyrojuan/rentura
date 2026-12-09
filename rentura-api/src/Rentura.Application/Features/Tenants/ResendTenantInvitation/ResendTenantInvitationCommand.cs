using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.Common;

namespace Rentura.Application.Features.Tenants.ResendTenantInvitation;

public sealed record ResendTenantInvitationCommand(
    Guid InvitationId) : ICommand<TenantInvitationDeliveryResponse>;
