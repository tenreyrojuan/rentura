using System.Text.Json;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Rentura.Persistence.Converters;

internal sealed class UpperSnakeCaseEnumConverter<TEnum> : ValueConverter<TEnum, string>
    where TEnum : struct, Enum
{
    public UpperSnakeCaseEnumConverter()
        : base(value => ToUpperSnakeCase(value), value => FromUpperSnakeCase(value))
    {
    }

    private static string ToUpperSnakeCase(TEnum value) =>
        JsonNamingPolicy.SnakeCaseUpper.ConvertName(value.ToString());

    private static TEnum FromUpperSnakeCase(string value)
    {
        foreach (var candidate in Enum.GetValues<TEnum>())
        {
            if (string.Equals(ToUpperSnakeCase(candidate), value, StringComparison.Ordinal))
            {
                return candidate;
            }
        }

        if (Enum.TryParse<TEnum>(value, ignoreCase: true, out var fallback))
        {
            return fallback;
        }

        throw new InvalidOperationException(
            $"No se pudo convertir el valor '{value}' al enum '{typeof(TEnum).Name}'.");
    }
}
