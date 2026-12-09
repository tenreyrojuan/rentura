using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Properties.GetProperty;
using Rentura.Application.Features.Properties.ListProperties;
using Rentura.Application.Features.Properties.ListUnits;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;

namespace Rentura.Application.UnitTests.Properties;

public sealed class PropertyQueryHandlersTests
{
    [Fact]
    public async Task ListProperties_ShouldFilterByOrgAndIncludeInactiveAndOrderByCreatedAtDesc()
    {
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero));
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var orgA = OrganizationId.New();
        var orgB = OrganizationId.New();

        var firstActive = Property.Create(
            orgA,
            "Edificio Primero",
            Address.Create("Av. Belgrano 100", "Tucumán").Value).Value;
        var unit1 = firstActive.AddUnit("1A", Money.Create(100_000m).Value).Value;
        var unit2 = firstActive.AddUnit("1B", Money.Create(120_000m).Value).Value;
        var unit3 = firstActive.AddUnit("1C", Money.Create(130_000m).Value).Value;
        firstActive.MarkUnitOccupied(unit1.Id);
        firstActive.ArchiveUnit(unit3.Id, hasActiveLeases: false, hasOpenTickets: false);

        dbContext.Properties.Add(firstActive);
        await dbContext.SaveChangesAsync();

        timeProvider.Advance(TimeSpan.FromHours(1));
        var secondInactive = Property.Create(
            orgA,
            "Edificio Archivado",
            Address.Create("Av. Mitre 200", "Tucumán").Value).Value;
        secondInactive.Archive(hasActiveLeases: false);
        dbContext.Properties.Add(secondInactive);
        await dbContext.SaveChangesAsync();

        timeProvider.Advance(TimeSpan.FromHours(1));
        var thirdActive = Property.Create(
            orgA,
            "Edificio Nuevo",
            Address.Create("Av. Sarmiento 300", "Tucumán").Value).Value;

        var otherOrgProperty = Property.Create(
            orgB,
            "Edificio Otra Org",
            Address.Create("Calle Falsa 123", "Salta").Value).Value;

        dbContext.Properties.AddRange(thirdActive, otherOrgProperty);
        await dbContext.SaveChangesAsync();

        var currentUser = new FakeCurrentUser(Guid.NewGuid(), orgA.Value, UserRole.Owner);
        var handler = new ListPropertiesQueryHandler(dbContext, currentUser);

        var activeOnlyResult = await handler.Handle(new ListPropertiesQuery(false), CancellationToken.None);
        Assert.True(activeOnlyResult.IsSuccess);
        Assert.Equal(2, activeOnlyResult.Value.Count);
        Assert.Equal(thirdActive.Id.Value, activeOnlyResult.Value[0].Id);
        Assert.Equal(firstActive.Id.Value, activeOnlyResult.Value[1].Id);
        Assert.Equal(2, activeOnlyResult.Value[1].Units);
        Assert.Equal(1, activeOnlyResult.Value[1].Occupied);
        Assert.Equal("Av. Belgrano 100", activeOnlyResult.Value[1].Address);
        Assert.Equal("Tucumán", activeOnlyResult.Value[1].City);

        var includeInactiveResult = await handler.Handle(new ListPropertiesQuery(true), CancellationToken.None);
        Assert.True(includeInactiveResult.IsSuccess);
        Assert.Equal(3, includeInactiveResult.Value.Count);
        Assert.Equal(thirdActive.Id.Value, includeInactiveResult.Value[0].Id);
        Assert.Equal(secondInactive.Id.Value, includeInactiveResult.Value[1].Id);
        Assert.Equal(PropertyStatus.Inactive, includeInactiveResult.Value[1].Status);
        Assert.Equal(firstActive.Id.Value, includeInactiveResult.Value[2].Id);
        Assert.DoesNotContain(includeInactiveResult.Value, p => p.Id == otherOrgProperty.Id.Value);
    }

    [Fact]
    public async Task GetProperty_ShouldReturnInactiveInSameOrgAndRejectOtherOrgOrMissing()
    {
        await using var dbContext = TestDbContextFactory.Create();

        var orgA = OrganizationId.New();
        var orgB = OrganizationId.New();

        var inactiveProperty = Property.Create(
            orgA,
            "Edificio Inactivo",
            Address.Create("Av. Roca 500", "Tucumán").Value).Value;
        inactiveProperty.AddUnit("PB", Money.Create(90_000m).Value);
        inactiveProperty.Archive(hasActiveLeases: false);

        var otherOrgProperty = Property.Create(
            orgB,
            "Edificio B",
            Address.Create("Av. Colón 900", "Córdoba").Value).Value;

        dbContext.Properties.AddRange(inactiveProperty, otherOrgProperty);
        await dbContext.SaveChangesAsync();

        var currentUser = new FakeCurrentUser(Guid.NewGuid(), orgA.Value, UserRole.Owner);
        var handler = new GetPropertyQueryHandler(dbContext, currentUser);

        var ownResult = await handler.Handle(
            new GetPropertyQuery(inactiveProperty.Id.Value),
            CancellationToken.None);
        Assert.True(ownResult.IsSuccess);
        Assert.Equal(inactiveProperty.Id.Value, ownResult.Value.Id);
        Assert.Equal(PropertyStatus.Inactive, ownResult.Value.Status);
        Assert.Equal(1, ownResult.Value.Units);
        Assert.Equal(0, ownResult.Value.Occupied);

        var otherOrgResult = await handler.Handle(
            new GetPropertyQuery(otherOrgProperty.Id.Value),
            CancellationToken.None);
        Assert.Equal(PropertyErrors.NotFound, otherOrgResult.Error);

        var missingResult = await handler.Handle(
            new GetPropertyQuery(Guid.NewGuid()),
            CancellationToken.None);
        Assert.Equal(PropertyErrors.NotFound, missingResult.Error);
    }

    [Fact]
    public async Task ListUnits_ShouldOrderByNumberAscFilterInactiveAndEnforceOrgIsolation()
    {
        await using var dbContext = TestDbContextFactory.Create();

        var orgA = OrganizationId.New();
        var orgB = OrganizationId.New();

        var property = Property.Create(
            orgA,
            "Edificio Central",
            Address.Create("25 de Mayo 100", "Tucumán").Value).Value;
        var unit2B = property.AddUnit("2B", Money.Create(220_000m).Value).Value;
        var unit1A = property.AddUnit("1A", Money.Create(180_000m).Value).Value;
        var unit3C = property.AddUnit("3C", Money.Create(250_000m).Value).Value;
        property.MarkUnitOccupied(unit2B.Id);
        property.ArchiveUnit(unit3C.Id, hasActiveLeases: false, hasOpenTickets: false);

        var otherOrgProperty = Property.Create(
            orgB,
            "Edificio Ajeno",
            Address.Create("San Juan 50", "Mendoza").Value).Value;
        otherOrgProperty.AddUnit("1A", Money.Create(100_000m).Value);

        dbContext.Properties.AddRange(property, otherOrgProperty);
        await dbContext.SaveChangesAsync();

        var currentUser = new FakeCurrentUser(Guid.NewGuid(), orgA.Value, UserRole.Owner);
        var handler = new ListUnitsQueryHandler(dbContext, currentUser);

        var activeUnitsResult = await handler.Handle(
            new ListUnitsQuery(property.Id.Value, IncludeInactive: false),
            CancellationToken.None);
        Assert.True(activeUnitsResult.IsSuccess);
        Assert.Equal(2, activeUnitsResult.Value.Count);
        Assert.Equal(unit1A.Id.Value, activeUnitsResult.Value[0].Id);
        Assert.Equal("1A", activeUnitsResult.Value[0].Number);
        Assert.Equal(UnitStatus.Available, activeUnitsResult.Value[0].Status);
        Assert.Equal(180_000m, activeUnitsResult.Value[0].MonthlyRent);
        Assert.Equal(unit2B.Id.Value, activeUnitsResult.Value[1].Id);
        Assert.Equal(UnitStatus.Occupied, activeUnitsResult.Value[1].Status);

        var allUnitsResult = await handler.Handle(
            new ListUnitsQuery(property.Id.Value, IncludeInactive: true),
            CancellationToken.None);
        Assert.True(allUnitsResult.IsSuccess);
        Assert.Equal(3, allUnitsResult.Value.Count);
        Assert.Equal(unit3C.Id.Value, allUnitsResult.Value[2].Id);
        Assert.Equal(UnitStatus.Inactive, allUnitsResult.Value[2].Status);

        var otherOrgResult = await handler.Handle(
            new ListUnitsQuery(otherOrgProperty.Id.Value, IncludeInactive: false),
            CancellationToken.None);
        Assert.Equal(PropertyErrors.NotFound, otherOrgResult.Error);
    }
}
