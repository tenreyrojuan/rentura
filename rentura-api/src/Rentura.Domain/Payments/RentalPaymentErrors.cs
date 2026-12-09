using Rentura.SharedKernel;

namespace Rentura.Domain.Payments;

public static class RentalPaymentErrors
{
    public static readonly Error InvalidOrganization = Error.Validation(
        "RentalPayment.InvalidOrganization",
        "La organización no es válida.");

    public static readonly Error InvalidLease = Error.Validation(
        "RentalPayment.InvalidLease",
        "El contrato no es válido.");

    public static readonly Error InvalidCreator = Error.Validation(
        "RentalPayment.InvalidCreator",
        "El usuario creador no es válido.");

    public static readonly Error InvalidCategory = Error.Validation(
        "RentalPayment.InvalidCategory",
        "Selecciona una categoría de pago válida.");

    public static readonly Error InvalidPeriodLabel = Error.Validation(
        "RentalPayment.InvalidPeriodLabel",
        "Selecciona un contrato y especifica el período.");

    public static readonly Error InvalidRentPeriodFormat = Error.Validation(
        "RentalPayment.InvalidRentPeriodFormat",
        "Para alquileres, el período debe tener formato AAAA-MM.");

    public static readonly Error RentDueDayNotInPeriod = Error.Validation(
        "RentalPayment.RentDueDayNotInPeriod",
        "El día de vencimiento no existe en ese período.");

    public static readonly Error MissingUtilityProvider = Error.Validation(
        "RentalPayment.MissingUtilityProvider",
        "Selecciona el servicio para el cargo.");

    public static readonly Error ProviderTooLong = Error.Validation(
        "RentalPayment.ProviderTooLong",
        "El nombre del servicio no puede superar 80 caracteres.");

    public static readonly Error InvalidAmount = Error.Validation(
        "RentalPayment.InvalidAmount",
        "El importe debe ser mayor a cero.");

    public static readonly Error DescriptionTooLong = Error.Validation(
        "RentalPayment.DescriptionTooLong",
        "La descripción no puede superar los 500 caracteres.");

    public static readonly Error ReferenceTooLong = Error.Validation(
        "RentalPayment.ReferenceTooLong",
        "La referencia no puede superar los 120 caracteres.");

    public static readonly Error CurrencyMismatch = Error.Validation(
        "RentalPayment.CurrencyMismatch",
        "La moneda del cargo no coincide con la moneda del contrato.");

    public static readonly Error OnlyPendingCanBeEdited = Error.Conflict(
        "RentalPayment.OnlyPendingCanBeEdited",
        "Solo se pueden editar cargos pendientes.");

    public static readonly Error OnlyPendingCanBePaid = Error.Conflict(
        "RentalPayment.OnlyPendingCanBePaid",
        "Solo se puede marcar como recibido un cargo pendiente.");

    public static readonly Error OnlyPendingCanBeCancelled = Error.Conflict(
        "RentalPayment.OnlyPendingCanBeCancelled",
        "Solo se pueden cancelar cargos pendientes.");

    public static Error InvalidRentDueDay(int dueDay) => Error.Validation(
        "RentalPayment.InvalidRentDueDay",
        $"El vencimiento del alquiler debe respetar el día {dueDay} del contrato.");
}
