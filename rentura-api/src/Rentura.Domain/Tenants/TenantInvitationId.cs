using Rentura.SharedKernel;

namespace Rentura.Domain.Tenants;

public readonly record struct TenantInvitationId(Guid Value) : IStronglyTypedId<TenantInvitationId>
{
    public static implicit operator Guid(TenantInvitationId id) => id.Value;

    public static TenantInvitationId New() => new(Guid.CreateVersion7());

    public static TenantInvitationId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();
}
