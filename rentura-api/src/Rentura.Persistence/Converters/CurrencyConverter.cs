using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Rentura.Domain.Common;

namespace Rentura.Persistence.Converters;

internal sealed class CurrencyConverter : ValueConverter<Currency, string>
{
    public CurrencyConverter()
        : base(currency => currency.Code, value => Currency.Create(value).Value)
    {
    }
}
