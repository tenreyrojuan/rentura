namespace Rentura.Api.Endpoints.Properties.Requests;

public sealed record CreatePropertyRequest(
    string? Name,
    string? Address,
    string? City);
