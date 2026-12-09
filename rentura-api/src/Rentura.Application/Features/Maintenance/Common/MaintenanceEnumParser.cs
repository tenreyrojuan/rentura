using System.Text.Json;

namespace Rentura.Application.Features.Maintenance.Common;

internal static class MaintenanceEnumParser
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
            var snakeCaseUpper = JsonNamingPolicy.SnakeCaseUpper.ConvertName(candidate.ToString());
            if (string.Equals(snakeCaseUpper, normalized, StringComparison.Ordinal))
            {
                result = candidate;
                return true;
            }
        }

        return false;
    }
}
