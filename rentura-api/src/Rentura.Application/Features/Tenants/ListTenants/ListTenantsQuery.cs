using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.Common;

namespace Rentura.Application.Features.Tenants.ListTenants;

public sealed record ListTenantsQuery : IQuery<IReadOnlyList<TenantResponse>>;
