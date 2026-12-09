namespace Rentura.Application.Abstractions;

public sealed record AccessTokenResult(string Token, DateTimeOffset ExpiresAtUtc);
