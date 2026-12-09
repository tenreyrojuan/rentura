using System.Text.Json;
using Rentura.SharedKernel;

namespace Rentura.Api.Infrastructure;

public static class EnumQueryParser
{
    public static bool TryParseSnakeCaseUpper<TEnum>(string? value, out TEnum result)
        where TEnum : struct, Enum
    {
        result = default;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var normalized = value.Trim();

        foreach (var candidate in Enum.GetValues<TEnum>())
        {
            var snakeCaseUpper = ToSnakeCaseUpper(candidate);
            if (string.Equals(snakeCaseUpper, normalized, StringComparison.Ordinal))
            {
                result = candidate;
                return true;
            }
        }

        return false;
    }

    public static Result<TEnum> Parse<TEnum>(string? value, string parameterName)
        where TEnum : struct, Enum
    {
        if (TryParseSnakeCaseUpper<TEnum>(value, out var parsed))
        {
            return parsed;
        }

        return Error.Validation(
            "Query.InvalidEnumValue",
            $"El valor '{value}' no es válido para el parámetro '{parameterName}'.");
    }

    public static string ToSnakeCaseUpper<TEnum>(TEnum value)
        where TEnum : struct, Enum =>
        JsonNamingPolicy.SnakeCaseUpper.ConvertName(value.ToString());
}
