using Rentura.Domain.Leasing;
using Rentura.SharedKernel;

namespace Rentura.Domain.Common;

public sealed record Money
{
    private Money()
    {
        Currency = Currency.Ars;
    }

    private Money(decimal amount, Currency currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; private set; }

    public Currency Currency { get; private set; }

    public static Money Zero(Currency? currency = null) => new(0m, currency ?? Currency.Ars);

    public static Result<Money> Create(decimal amount, Currency? currency = null)
    {
        var negativeCheck = Guard.AgainstNegative(amount, CommonErrors.MoneyNegative);
        if (negativeCheck.IsFailure)
        {
            return negativeCheck.Error;
        }

        var rounded = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        return new Money(rounded, currency ?? Currency.Ars);
    }

    public Result<Money> Add(Money other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (Currency != other.Currency)
        {
            return CommonErrors.MoneyCurrencyMismatch;
        }

        var sum = decimal.Round(Amount + other.Amount, 2, MidpointRounding.AwayFromZero);
        return new Money(sum, Currency);
    }

    public Result<Money> Multiply(decimal factor)
    {
        var negativeCheck = Guard.AgainstNegative(factor, CommonErrors.MoneyNegative);
        if (negativeCheck.IsFailure)
        {
            return negativeCheck.Error;
        }

        var product = decimal.Round(Amount * factor, 2, MidpointRounding.AwayFromZero);
        return new Money(product, Currency);
    }

    public Money Round(RoundingRule rule)
    {
        var rounded = rule switch
        {
            RoundingRule.None => Amount,
            RoundingRule.WholePeso => decimal.Round(Amount, 0, MidpointRounding.AwayFromZero),
            RoundingRule.TenPesos => decimal.Round(Amount / 10m, 0, MidpointRounding.AwayFromZero) * 10m,
            RoundingRule.HundredPesos => decimal.Round(Amount / 100m, 0, MidpointRounding.AwayFromZero) * 100m,
            _ => throw new ArgumentOutOfRangeException(nameof(rule), rule, "Regla de redondeo no soportada."),
        };

        return new Money(decimal.Round(rounded, 2, MidpointRounding.AwayFromZero), Currency);
    }
}
