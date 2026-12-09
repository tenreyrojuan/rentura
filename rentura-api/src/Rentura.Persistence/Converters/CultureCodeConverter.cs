using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Rentura.Domain.Common;

namespace Rentura.Persistence.Converters;

internal sealed class CultureCodeConverter : ValueConverter<CultureCode, string>
{
    public CultureCodeConverter()
        : base(code => code.Value, value => CultureCode.Create(value).Value)
    {
    }
}
