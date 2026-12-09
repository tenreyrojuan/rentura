using Rentura.SharedKernel;

namespace Rentura.Domain.Identity;

public static class UserErrors
{
    public static readonly Error MembershipAlreadyExists = Error.Conflict(
        "User.MembershipAlreadyExists",
        "Esta cuenta ya pertenece a la organización.");

    public static readonly Error MembershipNotFound = Error.NotFound(
        "User.MembershipNotFound",
        "No encontramos esta membresía en la organización.");

    public static readonly Error InvalidMembershipStatus = Error.Validation(
        "User.InvalidMembershipStatus",
        "Estado de inquilino inválido.");

    public static readonly Error InvalidRole = Error.Validation(
        "User.InvalidRole",
        "El perfil de usuario no es válido.");

    public static readonly Error InvalidOrganization = Error.Validation(
        "User.InvalidOrganization",
        "La organización no es válida.");

    public static readonly Error InvalidPasswordHash = Error.Validation(
        "User.InvalidPasswordHash",
        "El hash de contraseña no puede estar vacío.");

    public static readonly Error InvalidGoogleSubject = Error.Validation(
        "User.InvalidGoogleSubject",
        "El identificador de Google no es válido.");

    public static readonly Error InvalidAvatarUrl = Error.Validation(
        "User.InvalidAvatarUrl",
        "La URL del avatar supera la longitud permitida.");
}
