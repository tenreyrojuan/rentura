using Rentura.SharedKernel;

namespace Rentura.Domain.Properties;

public readonly record struct PropertyId(Guid Value) : IStronglyTypedId<PropertyId>
{
    public static implicit operator Guid(PropertyId id) => id.Value;

    public static PropertyId New() => new(Guid.CreateVersion7());

    public static PropertyId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();
}
