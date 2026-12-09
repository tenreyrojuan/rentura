using Rentura.Domain.Properties;

namespace Rentura.Application.Features.Properties.Common;

internal static class PropertyMapper
{
    public static PropertyListItemResponse ToResponse(Property property) =>
        new(
            property.Id.Value,
            property.Name,
            property.Address.Street,
            property.Address.City,
            property.Status,
            property.Units.Count(unit => unit.Status != UnitStatus.Inactive),
            property.Units.Count(unit => unit.Status == UnitStatus.Occupied));

    public static UnitListItemResponse ToUnitResponse(Unit unit) =>
        new(
            unit.Id.Value,
            unit.Number,
            unit.MonthlyRent.Amount,
            unit.Status);
}
