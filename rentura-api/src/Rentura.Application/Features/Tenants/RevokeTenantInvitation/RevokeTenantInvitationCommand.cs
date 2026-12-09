using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.Common;

namespace Rentura.Application.Features.Tenants.RevokeTenantInvitation;

public sealed record RevokeTenantInvitationCommand(
    Guid InvitationId) : ICommand<RevokeTenantInvitationResponse>;
