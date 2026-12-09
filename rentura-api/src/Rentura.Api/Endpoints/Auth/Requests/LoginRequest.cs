namespace Rentura.Api.Endpoints.Auth.Requests;

public sealed record LoginRequest(
    string? Email,
    string? Password,
    string? Role);
