using Rentura.SharedKernel;

namespace Rentura.Domain.Leasing;

public static class LeaseErrors
{
    public static readonly Error InvalidOrganization = Error.Validation(
        "Lease.InvalidOrganization",
        "La organización no es válida.");

    public static readonly Error InvalidUnit = Error.Validation(
        "Lease.InvalidUnit",
        "La unidad no es válida.");

    public static readonly Error InvalidTenant = Error.Validation(
        "Lease.InvalidTenant",
        "El inquilino no es válido.");

    public static readonly Error InvalidDates = Error.Validation(
        "Lease.InvalidDates",
        "Las fechas del contrato no son válidas.");

    public static readonly Error InvalidMonthlyRent = Error.Validation(
        "Lease.InvalidMonthlyRent",
        "El alquiler debe ser mayor a cero.");

    public static readonly Error InvalidDeposit = Error.Validation(
        "Lease.InvalidDeposit",
        "El depósito debe ser cero o mayor.");

    public static readonly Error CurrencyMismatch = Error.Validation(
        "Lease.CurrencyMismatch",
        "El depósito debe estar expresado en la misma moneda que el alquiler.");

    public static readonly Error InvalidDueDay = Error.Validation(
        "Lease.InvalidDueDay",
        "El día de vencimiento debe estar entre el 1 y el 28.");

    public static readonly Error InvalidAdjustmentConfiguration = Error.Validation(
        "Lease.InvalidAdjustmentConfiguration",
        "La configuración de ajuste del contrato no es válida.");

    public static readonly Error InvalidAdjustmentFrequency = Error.Validation(
        "Lease.InvalidAdjustmentFrequency",
        "Selecciona una periodicidad válida para el ajuste.");

    public static readonly Error InvalidInitialStatus = Error.Validation(
        "Lease.InvalidInitialStatus",
        "Estado inicial de contrato inválido.");

    public static readonly Error InvalidStatus = Error.Validation(
        "Lease.InvalidStatus",
        "Estado de contrato inválido.");

    public static readonly Error TerminatedCannotBeModified = Error.Conflict(
        "Lease.TerminatedCannotBeModified",
        "Un contrato finalizado no se puede modificar.");

    public static readonly Error ActiveLeaseOverlap = Error.Conflict(
        "Lease.ActiveLeaseOverlap",
        "La unidad ya tiene un contrato vigente en esas fechas.");

    public static readonly Error CannotExpireNonActive = Error.Conflict(
        "Lease.CannotExpireNonActive",
        "Solo se puede marcar como vencido un contrato vigente.");

    public static readonly Error CannotRevertToDraft = Error.Conflict(
        "Lease.CannotRevertToDraft",
        "No se puede volver a borrador un contrato vigente o vencido.");
}
