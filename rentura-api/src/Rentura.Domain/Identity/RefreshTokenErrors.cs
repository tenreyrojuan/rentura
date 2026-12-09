using Rentura.SharedKernel;

namespace Rentura.Domain.Identity;

public static class RefreshTokenErrors
{
    public static readonly Error InvalidTokenHash = Error.Validation(
        "RefreshToken.InvalidTokenHash",
        "El hash del token de renovación no es válido.");

    public static readonly Error InvalidUser = Error.Validation(
        "RefreshToken.InvalidUser",
        "El usuario del token no es válido.");

    public static readonly Error InvalidOrganization = Error.Validation(
        "RefreshToken.InvalidOrganization",
        "La organización del token no es válida.");

    public static readonly Error InvalidRole = Error.Validation(
        "RefreshToken.InvalidRole",
        "El perfil del token no es válido.");

    public static readonly Error InvalidExpiration = Error.Validation(
        "RefreshToken.InvalidExpiration",
        "La fecha de expiración debe ser posterior a la creación.");

    public static readonly Error AlreadyRevoked = Error.Unauthorized(
        "RefreshToken.AlreadyRevoked",
        "La sesión ya fue renovada o cerrada.");
}
