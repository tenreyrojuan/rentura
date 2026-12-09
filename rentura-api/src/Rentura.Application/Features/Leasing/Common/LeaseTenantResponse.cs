namespace Rentura.Application.Features.Leasing.Common;

public sealed record LeaseTenantResponse(
    Guid Id,
    string Name,
    string Email);
