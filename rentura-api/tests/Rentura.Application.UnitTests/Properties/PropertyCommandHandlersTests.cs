using Microsoft.EntityFrameworkCore;
using Rentura.Application.Features.Properties.ArchiveProperty;
using Rentura.Application.Features.Properties.CreateProperty;
using Rentura.Application.Features.Properties.UpdateProperty;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;

namespace Rentura.Application.UnitTests.Properties;

public sealed class PropertyCommandHandlersTests
{
    [Fact]
    public async Task CreateProperty_WithValidInput_ShouldPersistAndReturnActiveProperty()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var orgId = OrganizationId.New();
        var currentUser = new FakeCurrentUser(Guid.NewGuid(), orgId.Value, UserRole.Owner);
        var handler = new CreatePropertyCommandHandler(dbContext, currentUser);

        var result = await handler.Handle(
            new CreatePropertyCommand("  Edificio Demo  ", "  Av. Belgrano 1200 ", " San Miguel de Tucumán "),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Edificio Demo", result.Value.Name);
        Assert.Equal("Av. Belgrano 1200", result.Value.Address);
        Assert.Equal("San Miguel de Tucumán", result.Value.City);
        Assert.Equal(PropertyStatus.Active, result.Value.Status);
        Assert.Equal(0, result.Value.Units);
        Assert.Equal(0, result.Value.Occupied);

        dbContext.ChangeTracker.Clear();
        var persisted = await dbContext.Properties.SingleAsync(p => p.Id == PropertyId.From(result.Value.Id));
        Assert.Equal(orgId, persisted.OrganizationId);
        Assert.Equal("Edificio Demo", persisted.Name);
    }

    [Theory]
    [InlineData(null, "Calle 1", "Ciudad")]
    [InlineData("   ", "Calle 1", "Ciudad")]
    [InlineData("Edificio", "", "Ciudad")]
    [InlineData("Edificio", "Calle 1", "   ")]
    public async Task CreateProperty_WithInvalidFields_ShouldReturnInvalidCreateDetails(
        string? name,
        string? address,
        string? city)
    {
        await using var dbContext = TestDbContextFactory.Create();
        var currentUser = new FakeCurrentUser(Guid.NewGuid(), Guid.NewGuid(), UserRole.Owner);
        var handler = new CreatePropertyCommandHandler(dbContext, currentUser);

        var result = await handler.Handle(new CreatePropertyCommand(name, address, city), CancellationToken.None);

        Assert.Equal(PropertyErrors.InvalidCreateDetails, result.Error);
    }

    [Fact]
    public async Task UpdateProperty_ShouldSupportPartialUpdatesAndStatusTransitions()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var orgId = OrganizationId.New();
        var property = Property.Create(
            orgId,
            "Nombre Original",
            Address.Create("Calle Original 10", "Ciudad Original").Value).Value;
        dbContext.Properties.Add(property);
        await dbContext.SaveChangesAsync();

        var currentUser = new FakeCurrentUser(Guid.NewGuid(), orgId.Value, UserRole.Owner);
        var handler = new UpdatePropertyCommandHandler(dbContext, currentUser);

        var partialAddressResult = await handler.Handle(
            new UpdatePropertyCommand(property.Id.Value, null, "  Calle Nueva 20  ", null, null),
            CancellationToken.None);
        Assert.True(partialAddressResult.IsSuccess);
        Assert.Equal("Nombre Original", partialAddressResult.Value.Name);
        Assert.Equal("Calle Nueva 20", partialAddressResult.Value.Address);
        Assert.Equal("Ciudad Original", partialAddressResult.Value.City);

        var partialCityAndStatusResult = await handler.Handle(
            new UpdatePropertyCommand(property.Id.Value, "  Nombre Nuevo ", null, " Salta ", "INACTIVE"),
            CancellationToken.None);
        Assert.True(partialCityAndStatusResult.IsSuccess);
        Assert.Equal("Nombre Nuevo", partialCityAndStatusResult.Value.Name);
        Assert.Equal("Calle Nueva 20", partialCityAndStatusResult.Value.Address);
        Assert.Equal("Salta", partialCityAndStatusResult.Value.City);
        Assert.Equal(PropertyStatus.Inactive, partialCityAndStatusResult.Value.Status);

        var reactivateResult = await handler.Handle(
            new UpdatePropertyCommand(property.Id.Value, null, null, null, "ACTIVE"),
            CancellationToken.None);
        Assert.True(reactivateResult.IsSuccess);
        Assert.Equal(PropertyStatus.Active, reactivateResult.Value.Status);
    }

    [Fact]
    public async Task UpdateProperty_ShouldValidateInputsAndEnforceOrgIsolation()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var orgA = OrganizationId.New();
        var orgB = OrganizationId.New();

        var otherProperty = Property.Create(
            orgB,
            "Propiedad B",
            Address.Create("Calle B", "Ciudad B").Value).Value;
        dbContext.Properties.Add(otherProperty);
        await dbContext.SaveChangesAsync();

        var currentUser = new FakeCurrentUser(Guid.NewGuid(), orgA.Value, UserRole.Owner);
        var handler = new UpdatePropertyCommandHandler(dbContext, currentUser);

        Assert.Equal(
            PropertyErrors.NothingToUpdate,
            (await handler.Handle(new UpdatePropertyCommand(otherProperty.Id.Value, null, null, null, null), CancellationToken.None)).Error);

        Assert.Equal(
            PropertyErrors.InvalidName,
            (await handler.Handle(new UpdatePropertyCommand(otherProperty.Id.Value, "  ", null, null, null), CancellationToken.None)).Error);

        Assert.Equal(
            CommonErrors.AddressStreetInvalid,
            (await handler.Handle(new UpdatePropertyCommand(otherProperty.Id.Value, null, "", null, null), CancellationToken.None)).Error);

        Assert.Equal(
            CommonErrors.AddressCityInvalid,
            (await handler.Handle(new UpdatePropertyCommand(otherProperty.Id.Value, null, null, " ", null), CancellationToken.None)).Error);

        Assert.Equal(
            PropertyErrors.InvalidStatus,
            (await handler.Handle(new UpdatePropertyCommand(otherProperty.Id.Value, null, null, null, "OCCUPIED"), CancellationToken.None)).Error);

        Assert.Equal(
            PropertyErrors.NotFound,
            (await handler.Handle(new UpdatePropertyCommand(otherProperty.Id.Value, "Nuevo", null, null, null), CancellationToken.None)).Error);
    }

    [Fact]
    public async Task ArchiveProperty_AndUpdateToInactive_ShouldBlockWhenUnitHasActiveLease()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var orgId = OrganizationId.New();
        var property = Property.Create(
            orgId,
            "Edificio Con Contrato",
            Address.Create("Belgrano 100", "Tucumán").Value).Value;
        var unit = property.AddUnit("1A", Money.Create(200_000m).Value).Value;
        property.MarkUnitOccupied(unit.Id);

        var now = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        var lease = Lease.Create(
            orgId,
            unit.Id,
            UserId.New(),
            now,
            now.AddYears(1),
            unit.MonthlyRent,
            initialStatus: LeaseStatus.Active).Value;

        dbContext.Properties.Add(property);
        dbContext.Leases.Add(lease);
        await dbContext.SaveChangesAsync();

        var currentUser = new FakeCurrentUser(Guid.NewGuid(), orgId.Value, UserRole.Owner);
        var archiveHandler = new ArchivePropertyCommandHandler(dbContext, currentUser);
        var updateHandler = new UpdatePropertyCommandHandler(dbContext, currentUser);

        var archiveBlocked = await archiveHandler.Handle(
            new ArchivePropertyCommand(property.Id.Value),
            CancellationToken.None);
        Assert.Equal(PropertyErrors.CannotArchiveWithActiveLeases, archiveBlocked.Error);

        var updateBlocked = await updateHandler.Handle(
            new UpdatePropertyCommand(property.Id.Value, "Otro Nombre", null, null, "INACTIVE"),
            CancellationToken.None);
        Assert.Equal(PropertyErrors.CannotArchiveWithActiveLeases, updateBlocked.Error);

        dbContext.ChangeTracker.Clear();
        var persistedBefore = await dbContext.Properties.SingleAsync(p => p.Id == property.Id);
        Assert.Equal("Edificio Con Contrato", persistedBefore.Name);
        Assert.Equal(PropertyStatus.Active, persistedBefore.Status);

        var trackedLease = await dbContext.Leases.SingleAsync(l => l.Id == lease.Id);
        trackedLease.Terminate();
        await dbContext.SaveChangesAsync();

        var archiveSuccess = await archiveHandler.Handle(
            new ArchivePropertyCommand(property.Id.Value),
            CancellationToken.None);
        Assert.True(archiveSuccess.IsSuccess);
        Assert.Equal(PropertyStatus.Inactive, archiveSuccess.Value.Status);
    }
}
