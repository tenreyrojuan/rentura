using System.Globalization;
using Rentura.Domain.Payments;

namespace Rentura.Application.Features.Payments.Common;

internal static class PaymentInputParser
{
    public static bool TryParseCategory(string? rawCategory, out PaymentCategory category)
    {
        category = default;

        if (string.IsNullOrWhiteSpace(rawCategory))
        {
            return false;
        }

        switch (rawCategory.Trim())
        {
            case "RENT":
                category = PaymentCategory.Rent;
                return true;
            case "DEPOSIT":
                category = PaymentCategory.Deposit;
                return true;
            case "UTILITY":
                category = PaymentCategory.Utility;
                return true;
            case "MAINTENANCE":
                category = PaymentCategory.Maintenance;
                return true;
            case "OTHER":
                category = PaymentCategory.Other;
                return true;
            default:
                return false;
        }
    }

    public static bool TryParseUtcDate(string? rawDate, out DateTimeOffset utcDate)
    {
        utcDate = default;

        if (string.IsNullOrWhiteSpace(rawDate))
        {
            return false;
        }

        return DateTimeOffset.TryParse(
            rawDate.Trim(),
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out utcDate);
    }
}
