namespace Rentura.Api.Endpoints.Properties.Requests;

public sealed record UpdatePropertyRequest(
    string? Name,
    string? Address,
    string? City,
    string? Status);
