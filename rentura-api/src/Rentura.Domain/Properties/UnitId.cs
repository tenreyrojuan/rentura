using Rentura.SharedKernel;

namespace Rentura.Domain.Properties;

public readonly record struct UnitId(Guid Value) : IStronglyTypedId<UnitId>
{
    public static implicit operator Guid(UnitId id) => id.Value;

    public static UnitId New() => new(Guid.CreateVersion7());

    public static UnitId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();
}
