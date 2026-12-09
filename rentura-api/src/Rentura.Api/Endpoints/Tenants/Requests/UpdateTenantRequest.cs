namespace Rentura.Api.Endpoints.Tenants.Requests;

public sealed record UpdateTenantRequest(
    string? Name,
    string? Status);
