using Rentura.SharedKernel;

namespace Rentura.Domain.Payments;

public readonly record struct RentalPaymentId(Guid Value) : IStronglyTypedId<RentalPaymentId>
{
    public static implicit operator Guid(RentalPaymentId id) => id.Value;

    public static RentalPaymentId New() => new(Guid.CreateVersion7());

    public static RentalPaymentId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();
}
