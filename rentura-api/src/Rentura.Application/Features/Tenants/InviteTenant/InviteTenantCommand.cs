using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.Common;

namespace Rentura.Application.Features.Tenants.InviteTenant;

public sealed record InviteTenantCommand(
    string? Name,
    string? Email) : ICommand<TenantInvitationDeliveryResponse>;
