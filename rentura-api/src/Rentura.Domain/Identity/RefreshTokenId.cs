using Rentura.SharedKernel;

namespace Rentura.Domain.Identity;

public readonly record struct RefreshTokenId(Guid Value) : IStronglyTypedId<RefreshTokenId>
{
    public static implicit operator Guid(RefreshTokenId id) => id.Value;

    public static RefreshTokenId New() => new(Guid.CreateVersion7());

    public static RefreshTokenId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();
}
