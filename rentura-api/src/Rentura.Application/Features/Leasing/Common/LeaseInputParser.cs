using System.Globalization;
using Rentura.Domain.Common;
using Rentura.Domain.Leasing;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Leasing.Common;

internal static class LeaseInputParser
{
    public static bool TryParseUtcDateTimeOffset(string? rawValue, out DateTimeOffset result)
    {
        result = default;
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return false;
        }

        return DateTimeOffset.TryParse(
            rawValue.Trim(),
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out result);
    }

    public static bool TryParseAdjustmentIndex(string? rawValue, out AdjustmentIndex result)
    {
        result = default;
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return false;
        }

        switch (rawValue.Trim())
        {
            case "NONE":
                result = AdjustmentIndex.None;
                return true;
            case "ICL":
                result = AdjustmentIndex.Icl;
                return true;
            case "IPC":
                result = AdjustmentIndex.Ipc;
                return true;
            case "CASA_PROPIA":
                result = AdjustmentIndex.CasaPropia;
                return true;
            case "OTHER":
                result = AdjustmentIndex.Other;
                return true;
            default:
                return false;
        }
    }

    public static bool TryParseRoundingRule(string? rawValue, out RoundingRule result)
    {
        result = default;
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return false;
        }

        switch (rawValue.Trim())
        {
            case "NONE":
                result = RoundingRule.None;
                return true;
            case "WHOLE_PESO":
                result = RoundingRule.WholePeso;
                return true;
            case "TEN_PESOS":
                result = RoundingRule.TenPesos;
                return true;
            case "HUNDRED_PESOS":
                result = RoundingRule.HundredPesos;
                return true;
            default:
                return false;
        }
    }

    public static bool TryParseLeaseStatus(string? rawValue, out LeaseStatus result)
    {
        result = default;
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return false;
        }

        switch (rawValue.Trim())
        {
            case "DRAFT":
                result = LeaseStatus.Draft;
                return true;
            case "ACTIVE":
                result = LeaseStatus.Active;
                return true;
            case "EXPIRED":
                result = LeaseStatus.Expired;
                return true;
            case "TERMINATED":
                result = LeaseStatus.Terminated;
                return true;
            default:
                return false;
        }
    }

    public static Result<(Money MonthlyRent, Money Deposit)> CreateMoneyPair(
        decimal monthlyRentAmount,
        decimal depositAmount,
        Currency currency)
    {
        if (monthlyRentAmount <= 0m)
        {
            return LeaseErrors.InvalidMonthlyRent;
        }

        if (depositAmount < 0m)
        {
            return LeaseErrors.InvalidDeposit;
        }

        var monthlyRentResult = Money.Create(monthlyRentAmount, currency);
        if (monthlyRentResult.IsFailure)
        {
            return monthlyRentResult.Error;
        }

        var depositResult = Money.Create(depositAmount, currency);
        if (depositResult.IsFailure)
        {
            return depositResult.Error;
        }

        return (monthlyRentResult.Value, depositResult.Value);
    }
}
