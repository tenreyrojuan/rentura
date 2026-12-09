using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Rentura.SharedKernel;

namespace Rentura.Persistence.Converters;

internal sealed class StronglyTypedIdValueConverter<TId> : ValueConverter<TId, Guid>
    where TId : struct, IStronglyTypedId<TId>
{
    public StronglyTypedIdValueConverter()
        : base(id => id.Value, value => FromGuid(value))
    {
    }

    private static TId FromGuid(Guid value) => TId.From(value);
}
