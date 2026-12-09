using Rentura.SharedKernel;

namespace Rentura.Domain.Common;

public static class CommonErrors
{
    public static readonly Error EmailInvalid = Error.Validation(
        "Common.EmailInvalid",
        "Ingresa un correo electrónico válido.");

    public static readonly Error PersonNameInvalid = Error.Validation(
        "Common.PersonNameInvalid",
        "El nombre debe tener entre 2 y 120 caracteres.");

    public static readonly Error CurrencyInvalid = Error.Validation(
        "Common.CurrencyInvalid",
        "La moneda debe ser un código ISO de tres letras.");

    public static readonly Error MoneyNegative = Error.Validation(
        "Common.MoneyNegative",
        "El importe debe ser cero o mayor.");

    public static readonly Error MoneyCurrencyMismatch = Error.Validation(
        "Common.MoneyCurrencyMismatch",
        "No se pueden operar montos de monedas distintas.");

    public static readonly Error AddressStreetInvalid = Error.Validation(
        "Common.AddressStreetInvalid",
        "La dirección debe tener entre 1 y 255 caracteres.");

    public static readonly Error AddressCityInvalid = Error.Validation(
        "Common.AddressCityInvalid",
        "La ciudad debe tener entre 1 y 120 caracteres.");

    public static readonly Error SlugInvalid = Error.Validation(
        "Common.SlugInvalid",
        "El identificador URL debe contener solo minúsculas, números y guiones.");

    public static readonly Error CultureCodeInvalid = Error.Validation(
        "Common.CultureCodeInvalid",
        "El código de cultura no es válido.");
}
