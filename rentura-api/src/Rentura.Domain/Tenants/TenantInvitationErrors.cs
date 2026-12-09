using Rentura.SharedKernel;

namespace Rentura.Domain.Tenants;

public static class TenantInvitationErrors
{
    public static readonly Error InvalidOrganization = Error.Validation(
        "TenantInvitation.InvalidOrganization",
        "La organización no es válida.");

    public static readonly Error InvalidInviter = Error.Validation(
        "TenantInvitation.InvalidInviter",
        "El usuario que invita no es válido.");

    public static readonly Error InvalidTokenHash = Error.Validation(
        "TenantInvitation.InvalidTokenHash",
        "El enlace de invitación no es válido.");

    public static readonly Error InvalidExpiration = Error.Validation(
        "TenantInvitation.InvalidExpiration",
        "La fecha de expiración de la invitación no es válida.");

    public static readonly Error NotPending = Error.NotFound(
        "TenantInvitation.NotPending",
        "No encontramos una invitación pendiente.");

    public static readonly Error InvalidOrExpired = Error.Conflict(
        "TenantInvitation.InvalidOrExpired",
        "La invitación no existe, venció o ya fue utilizada.");
}
