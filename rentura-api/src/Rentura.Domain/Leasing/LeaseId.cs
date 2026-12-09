using Rentura.SharedKernel;

namespace Rentura.Domain.Leasing;

public readonly record struct LeaseId(Guid Value) : IStronglyTypedId<LeaseId>
{
    public static implicit operator Guid(LeaseId id) => id.Value;

    public static LeaseId New() => new(Guid.CreateVersion7());

    public static LeaseId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();
}
