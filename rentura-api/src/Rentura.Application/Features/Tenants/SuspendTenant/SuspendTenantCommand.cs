using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.Common;

namespace Rentura.Application.Features.Tenants.SuspendTenant;

public sealed record SuspendTenantCommand(Guid TenantId) : ICommand<TenantResponse>;
