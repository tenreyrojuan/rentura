namespace Rentura.Api.Endpoints.Tenants.Requests;

public sealed record InviteTenantRequest(
    string? Name,
    string? Email);
