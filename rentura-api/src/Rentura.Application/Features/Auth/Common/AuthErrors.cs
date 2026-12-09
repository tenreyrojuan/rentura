using Rentura.SharedKernel;

namespace Rentura.Application.Features.Auth.Common;

public static class AuthErrors
{
    public static readonly Error MissingLoginCredentials = Error.Validation(
        "Auth.MissingLoginCredentials",
        "Completa correo, contraseña y perfil.");

    public static readonly Error InvalidCredentials = Error.Unauthorized(
        "Auth.InvalidCredentials",
        "El correo o la contraseña no son correctos.");

    public static readonly Error RoleNotAllowed = Error.Unauthorized(
        "Auth.RoleNotAllowed",
        "La cuenta no tiene acceso con el perfil seleccionado.");

    public static readonly Error MissingRefreshToken = Error.Validation(
        "Auth.MissingRefreshToken",
        "Falta el token de renovación.");

    public static readonly Error SessionExpired = Error.Unauthorized(
        "Auth.SessionExpired",
        "La sesión venció. Inicia sesión nuevamente.");

    public static readonly Error NoActiveOrganization = Error.Unauthorized(
        "Auth.NoActiveOrganization",
        "La cuenta ya no tiene una organización activa.");

    public static readonly Error SessionAlreadyRefreshedOrClosed = Error.Unauthorized(
        "Auth.SessionAlreadyRefreshedOrClosed",
        "La sesión ya fue renovada o cerrada.");
}
