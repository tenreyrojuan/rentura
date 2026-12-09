using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.Common;

namespace Rentura.Application.Features.Tenants.ListTenantInvitations;

public sealed record ListTenantInvitationsQuery : IQuery<IReadOnlyList<TenantInvitationResponse>>;
