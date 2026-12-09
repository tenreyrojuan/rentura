using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.Common;

namespace Rentura.Application.Features.Tenants.UpdateTenant;

public sealed record UpdateTenantCommand(
    Guid TenantId,
    string? Name,
    string? Status) : ICommand<TenantResponse>;
