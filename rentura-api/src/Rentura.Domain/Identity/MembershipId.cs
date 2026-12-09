using Rentura.SharedKernel;

namespace Rentura.Domain.Identity;

public readonly record struct MembershipId(Guid Value) : IStronglyTypedId<MembershipId>
{
    public static implicit operator Guid(MembershipId id) => id.Value;

    public static MembershipId New() => new(Guid.CreateVersion7());

    public static MembershipId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();
}
