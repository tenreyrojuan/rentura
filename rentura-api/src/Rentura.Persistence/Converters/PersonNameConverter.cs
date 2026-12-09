using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Rentura.Domain.Common;

namespace Rentura.Persistence.Converters;

internal sealed class PersonNameConverter : ValueConverter<PersonName, string>
{
    public PersonNameConverter()
        : base(name => name.Value, value => PersonName.Create(value).Value)
    {
    }
}
