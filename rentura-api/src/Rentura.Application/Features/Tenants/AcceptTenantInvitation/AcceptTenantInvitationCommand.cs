using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.Common;

namespace Rentura.Application.Features.Tenants.AcceptTenantInvitation;

public sealed record AcceptTenantInvitationCommand(
    string? Token,
    string? Password) : ICommand<AcceptTenantInvitationResponse>;
