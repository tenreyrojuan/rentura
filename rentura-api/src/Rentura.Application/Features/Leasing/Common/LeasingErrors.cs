using Rentura.SharedKernel;

namespace Rentura.Application.Features.Leasing.Common;

public static class LeasingErrors
{
    public static readonly Error Unauthenticated = Error.Unauthorized(
        "Lease.Unauthenticated",
        "Inicia sesión para continuar.");

    public static readonly Error OwnerRoleRequired = Error.Forbidden(
        "Lease.OwnerRoleRequired",
        "Solo el propietario puede gestionar contratos.");

    public static readonly Error Forbidden = Error.Forbidden(
        "Lease.Forbidden",
        "No tienes permisos para acceder a este recurso.");

    public static readonly Error NothingToUpdate = Error.Validation(
        "Lease.NothingToUpdate",
        "Indica al menos un campo para actualizar.");

    public static readonly Error BothDatesRequired = Error.Validation(
        "Lease.BothDatesRequired",
        "Envía juntas las fechas de inicio y vencimiento.");

    public static readonly Error UnitNotAvailable = Error.NotFound(
        "Lease.UnitNotAvailable",
        "No encontramos una unidad disponible.");

    public static readonly Error TenantNotInOrganization = Error.NotFound(
        "Lease.TenantNotInOrganization",
        "El inquilino no pertenece a esta organización.");

    public static readonly Error NotFound = Error.NotFound(
        "Lease.NotFound",
        "No encontramos el contrato.");
}
