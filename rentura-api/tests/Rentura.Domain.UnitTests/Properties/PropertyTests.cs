using Rentura.Domain.Common;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;

namespace Rentura.Domain.UnitTests.Properties;

public sealed class PropertyTests
{
    [Fact]
    public void Property_AddAndUpdateUnits_ShouldEnforceBusinessRules()
    {
        var property = Property.Create(
            OrganizationId.New(),
            "Edificio Demo",
            Address.Create("Av. Belgrano 1200", "San Miguel de Tucumán").Value).Value;

        var rent = Money.Create(320_000m).Value;
        var unitResult = property.AddUnit(" 2A ", rent);
        Assert.True(unitResult.IsSuccess);
        var unit = unitResult.Value;
        Assert.Equal("2A", unit.Number);
        Assert.Equal(UnitStatus.Available, unit.Status);

        var duplicateUnit = property.AddUnit("2A", rent);
        Assert.Equal(PropertyErrors.DuplicateUnitNumber, duplicateUnit.Error);

        var occupyForbidden = property.UpdateUnit(
            unit.Id,
            null,
            null,
            UnitStatus.Occupied,
            hasActiveLeases: false,
            hasOpenTickets: false);
        Assert.Equal(PropertyErrors.CannotAssignOccupiedDirectly, occupyForbidden.Error);

        var activeLeaseConflict = property.ArchiveUnit(
            unit.Id,
            hasActiveLeases: true,
            hasOpenTickets: false);
        Assert.Equal(PropertyErrors.CannotChangeUnitStatusWithActiveLeases, activeLeaseConflict.Error);

        var openTicketsConflict = property.ArchiveUnit(
            unit.Id,
            hasActiveLeases: false,
            hasOpenTickets: true);
        Assert.Equal(PropertyErrors.CannotChangeUnitStatusWithOpenTickets, openTicketsConflict.Error);

        Assert.True(property.MarkUnitOccupied(unit.Id).IsSuccess);
        Assert.Equal(UnitStatus.Occupied, unit.Status);

        Assert.True(property.ReleaseUnit(unit.Id).IsSuccess);
        Assert.Equal(UnitStatus.Available, unit.Status);

        var archivePropertyBlocked = property.Archive(hasActiveLeases: true);
        Assert.Equal(PropertyErrors.CannotArchiveWithActiveLeases, archivePropertyBlocked.Error);

        Assert.True(property.Archive(hasActiveLeases: false).IsSuccess);
        Assert.Equal(PropertyStatus.Inactive, property.Status);

        Assert.Equal(
            PropertyErrors.ArchivedCannotAddUnits,
            property.AddUnit("3B", rent).Error);
    }

    [Fact]
    public void Property_Create_ShouldValidateOrganizationAndName()
    {
        var validAddress = Address.Create("Av. Belgrano 1200", "Tucumán").Value;

        var invalidOrg = Property.Create(default, "Edificio", validAddress);
        Assert.Equal(PropertyErrors.InvalidOrganization, invalidOrg.Error);

        var emptyName = Property.Create(OrganizationId.New(), "   ", validAddress);
        Assert.Equal(PropertyErrors.InvalidName, emptyName.Error);

        var longName = Property.Create(OrganizationId.New(), new string('a', 121), validAddress);
        Assert.Equal(PropertyErrors.InvalidName, longName.Error);

        var created = Property.Create(OrganizationId.New(), "  Edificio Norte  ", validAddress);
        Assert.True(created.IsSuccess);
        Assert.Equal("Edificio Norte", created.Value.Name);
        Assert.Equal(PropertyStatus.Active, created.Value.Status);
    }

    [Fact]
    public void Property_UpdateDetailsAndActivate_ShouldValidateAndUpdateState()
    {
        var property = Property.Create(
            OrganizationId.New(),
            "Original",
            Address.Create("Calle 1", "Ciudad 1").Value).Value;

        Assert.Equal(PropertyErrors.NothingToUpdate, property.UpdateDetails(null, null).Error);
        Assert.Equal(PropertyErrors.InvalidName, property.UpdateDetails(" ", null).Error);

        var newAddress = Address.Create("Calle 2", "Ciudad 2").Value;
        Assert.True(property.UpdateDetails("  Actualizado ", newAddress).IsSuccess);
        Assert.Equal("Actualizado", property.Name);
        Assert.Equal("Calle 2", property.Address.Street);
        Assert.Equal("Ciudad 2", property.Address.City);

        Assert.True(property.Archive(hasActiveLeases: false).IsSuccess);
        Assert.Equal(PropertyStatus.Inactive, property.Status);

        Assert.True(property.Activate().IsSuccess);
        Assert.Equal(PropertyStatus.Active, property.Status);
    }

    [Fact]
    public void Property_UpdateUnitAndOccupancy_ShouldEnforceAllInvariants()
    {
        var property = Property.Create(
            OrganizationId.New(),
            "Torre Sur",
            Address.Create("San Martín 500", "Córdoba").Value).Value;

        var unitA = property.AddUnit("1A", Money.Create(100_000m).Value).Value;
        var unitB = property.AddUnit("1B", Money.Create(120_000m).Value).Value;

        Assert.Equal(
            PropertyErrors.InvalidUnitNumber,
            property.AddUnit(" ", Money.Create(100_000m).Value).Error);

        Assert.Equal(
            PropertyErrors.InvalidMonthlyRent,
            property.AddUnit("1C", Money.Zero()).Error);

        Assert.Equal(
            PropertyErrors.NothingToUpdate,
            property.UpdateUnit(unitA.Id, null, null, null, false, false).Error);

        Assert.Equal(
            PropertyErrors.UnitNotFound,
            property.UpdateUnit(UnitId.New(), "9Z", null, null, false, false).Error);

        Assert.Equal(
            PropertyErrors.DuplicateUnitNumber,
            property.UpdateUnit(unitA.Id, "1B", null, null, false, false).Error);

        var updateSameNumberAndRent = property.UpdateUnit(
            unitA.Id,
            " 1A ",
            Money.Create(115_000m).Value,
            UnitStatus.Maintenance,
            hasActiveLeases: false,
            hasOpenTickets: false);
        Assert.True(updateSameNumberAndRent.IsSuccess);
        Assert.Equal("1A", unitA.Number);
        Assert.Equal(115_000m, unitA.MonthlyRent.Amount);
        Assert.Equal(UnitStatus.Maintenance, unitA.Status);

        Assert.True(property.ArchiveUnit(unitB.Id, false, false).IsSuccess);
        Assert.Equal(UnitStatus.Inactive, unitB.Status);

        Assert.Equal(
            PropertyErrors.UnitInactiveCannotBeOccupied,
            property.MarkUnitOccupied(unitB.Id).Error);

        Assert.Equal(
            PropertyErrors.UnitNotFound,
            property.MarkUnitOccupied(UnitId.New()).Error);

        Assert.Equal(
            PropertyErrors.UnitNotFound,
            property.ReleaseUnit(UnitId.New()).Error);
    }
}
