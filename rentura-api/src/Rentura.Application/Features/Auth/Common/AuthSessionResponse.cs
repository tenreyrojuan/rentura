namespace Rentura.Application.Features.Auth.Common;

public sealed record AuthSessionResponse(
    string AccessToken,
    string RefreshToken,
    AuthUserResponse User);
