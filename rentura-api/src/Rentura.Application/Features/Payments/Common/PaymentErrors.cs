using Rentura.SharedKernel;

namespace Rentura.Application.Features.Payments.Common;

public static class PaymentErrors
{
    public static readonly Error ActiveLeaseNotFound = Error.NotFound(
        "Payment.ActiveLeaseNotFound",
        "No encontramos un contrato vigente.");

    public static readonly Error NotFound = Error.NotFound(
        "Payment.NotFound",
        "No encontramos este cargo.");

    public static readonly Error DuplicateCharge = Error.Conflict(
        "Payment.DuplicateCharge",
        "Ya existe un cargo de esa categoría para ese período.");

    public static readonly Error MissingDueDate = Error.Validation(
        "Payment.MissingDueDate",
        "Indica la fecha de vencimiento del cargo.");

    public static readonly Error InvalidDueDate = Error.Validation(
        "Payment.InvalidDueDate",
        "La fecha de vencimiento no es válida.");

    public static readonly Error NoFieldsToUpdate = Error.Validation(
        "Payment.NoFieldsToUpdate",
        "Indica al menos un campo para actualizar.");

    public static readonly Error InvalidLeaseIdQuery = Error.Validation(
        "Payment.InvalidLeaseIdQuery",
        "El identificador de contrato no es válido.");
}
