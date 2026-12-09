using Rentura.SharedKernel;

namespace Rentura.Domain.Organizations;

public readonly record struct OrganizationId(Guid Value) : IStronglyTypedId<OrganizationId>
{
    public static implicit operator Guid(OrganizationId id) => id.Value;

    public static OrganizationId New() => new(Guid.CreateVersion7());

    public static OrganizationId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();
}
