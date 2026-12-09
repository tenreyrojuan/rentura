using Rentura.SharedKernel;

namespace Rentura.Domain.Identity;

public readonly record struct UserId(Guid Value) : IStronglyTypedId<UserId>
{
    public static implicit operator Guid(UserId id) => id.Value;

    public static UserId New() => new(Guid.CreateVersion7());

    public static UserId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();
}
