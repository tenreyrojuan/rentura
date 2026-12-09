using Rentura.SharedKernel;

namespace Rentura.Application.Features.Tenants.Common;

public static class TenantErrors
{
    public static readonly Error Unauthorized = Error.Unauthorized(
        "Tenants.Unauthorized",
        "Inicia sesión para continuar.");

    public static readonly Error NoFieldsToUpdate = Error.Validation(
        "Tenants.NoFieldsToUpdate",
        "Indica al menos un campo para actualizar.");

    public static readonly Error TenantNotFound = Error.NotFound(
        "Tenants.NotFound",
        "No encontramos este inquilino.");

    public static readonly Error AlreadyActiveTenant = Error.Conflict(
        "Tenants.AlreadyActiveTenant",
        "Este correo ya tiene acceso como inquilino.");

    public static readonly Error ActiveInvitationAlreadyExists = Error.Conflict(
        "Tenants.ActiveInvitationAlreadyExists",
        "Ya existe una invitación vigente para ese correo.");

    public static readonly Error InvalidInvitationToken = Error.Validation(
        "Tenants.InvalidInvitationToken",
        "El enlace de invitación no es válido.");

    public static readonly Error InvitationNotFoundOrExpired = Error.NotFound(
        "Tenants.InvitationNotFoundOrExpired",
        "La invitación venció o ya fue utilizada.");

    public static readonly Error InvalidPassword = Error.Validation(
        "Tenants.InvalidPassword",
        "La contraseña debe tener entre 8 y 128 caracteres.");

    public static readonly Error PasswordRequiredForNewAccount = Error.Validation(
        "Tenants.PasswordRequiredForNewAccount",
        "Crea una contraseña para activar tu cuenta.");
}
