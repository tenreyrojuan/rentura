using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Rentura.Domain.Common;

namespace Rentura.Persistence.Converters;

internal sealed class EmailConverter : ValueConverter<Email, string>
{
    public EmailConverter()
        : base(email => email.Value, value => Email.Create(value).Value)
    {
    }
}
