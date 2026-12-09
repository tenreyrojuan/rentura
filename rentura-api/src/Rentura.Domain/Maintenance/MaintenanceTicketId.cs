using Rentura.SharedKernel;

namespace Rentura.Domain.Maintenance;

public readonly record struct MaintenanceTicketId(Guid Value) : IStronglyTypedId<MaintenanceTicketId>
{
    public static implicit operator Guid(MaintenanceTicketId id) => id.Value;

    public static MaintenanceTicketId New() => new(Guid.CreateVersion7());

    public static MaintenanceTicketId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();
}
