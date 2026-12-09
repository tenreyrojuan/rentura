namespace Rentura.Api.Endpoints.Tenants.Requests;

public sealed record AcceptTenantInvitationRequest(
    string? Token,
    string? Password);
