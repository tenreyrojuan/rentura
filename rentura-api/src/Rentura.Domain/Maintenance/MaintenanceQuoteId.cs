using Rentura.SharedKernel;

namespace Rentura.Domain.Maintenance;

public readonly record struct MaintenanceQuoteId(Guid Value) : IStronglyTypedId<MaintenanceQuoteId>
{
    public static implicit operator Guid(MaintenanceQuoteId id) => id.Value;

    public static MaintenanceQuoteId New() => new(Guid.CreateVersion7());

    public static MaintenanceQuoteId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();
}
