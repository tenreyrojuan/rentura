using System.Globalization;
using Rentura.SharedKernel;

namespace Rentura.Domain.Common;

public sealed record CultureCode
{
    public const string DefaultCode = "es-AR";
    public const int MaxLength = 20;

    public static readonly CultureCode Default = new(DefaultCode);

    private static readonly Dictionary<string, string> KnownCultures = CultureInfo
        .GetCultures(CultureTypes.NeutralCultures | CultureTypes.SpecificCultures)
        .Where(culture => !string.IsNullOrEmpty(culture.Name))
        .GroupBy(culture => culture.Name, StringComparer.OrdinalIgnoreCase)
        .ToDictionary(group => group.Key, group => group.First().Name, StringComparer.OrdinalIgnoreCase);

    private CultureCode(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<CultureCode> Create(string? value)
    {
        var emptyCheck = Guard.AgainstNullOrWhiteSpace(value, CommonErrors.CultureCodeInvalid);
        if (emptyCheck.IsFailure)
        {
            return emptyCheck.Error;
        }

        var normalized = value!.Trim();
        if (normalized.Length > MaxLength || !KnownCultures.TryGetValue(normalized, out var canonicalName))
        {
            return CommonErrors.CultureCodeInvalid;
        }

        return new CultureCode(canonicalName);
    }

    public override string ToString() => Value;
}
