using System.Text.RegularExpressions;
using Rentura.SharedKernel;

namespace Rentura.Domain.Common;

public sealed record Currency
{
    public const int CodeLength = 3;
    public const string DefaultCode = "ARS";

    public static readonly Currency Ars = new(DefaultCode);

    private static readonly Regex IsoCodePattern = new(
        "^[A-Z]{3}$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private Currency(string code)
    {
        Code = code;
    }

    public string Code { get; }

    public static Result<Currency> Create(string? value)
    {
        var emptyCheck = Guard.AgainstNullOrWhiteSpace(value, CommonErrors.CurrencyInvalid);
        if (emptyCheck.IsFailure)
        {
            return emptyCheck.Error;
        }

        var normalized = value!.Trim().ToUpperInvariant();
        var formatCheck = Guard.Against(
            normalized.Length != CodeLength || !IsoCodePattern.IsMatch(normalized),
            CommonErrors.CurrencyInvalid);

        return formatCheck.IsFailure
            ? formatCheck.Error
            : new Currency(normalized);
    }

    public override string ToString() => Code;
}
