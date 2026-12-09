using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Rentura.Domain.Common;

namespace Rentura.Persistence.Converters;

internal sealed class SlugConverter : ValueConverter<Slug, string>
{
    public SlugConverter()
        : base(slug => slug.Value, value => Slug.Create(value).Value)
    {
    }
}
