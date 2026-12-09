using Microsoft.EntityFrameworkCore;
using Rentura.Application.Features.Properties.ArchiveUnit;
using Rentura.Application.Features.Properties.CreateUnit;
using Rentura.Application.Features.Properties.UpdateUnit;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Maintenance;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;

namespace Rentura.Application.UnitTests.Properties;

public sealed class UnitCommandHandlersTests
{
    [Fact]
    public async Task CreateUnit_WithActiveProperty_ShouldPersistAndRejectDuplicatesAndArchived()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var orgA = OrganizationId.New();
        var orgB = OrganizationId.New();

        var activeProperty = Property.Create(
            orgA,
            "Edificio Activo",
            Address.Create("Belgrano 100", "Tucumán").Value).Value;
        var archivedProperty = Property.Create(
            orgA,
            "Edificio Archivado",
            Address.Create("Mitre 200", "Tucumán").Value).Value;
        archivedProperty.Archive(hasActiveLeases: false);
        var otherOrgProperty = Property.Create(
            orgB,
            "Edificio B",
            Address.Create("Colón 300", "Córdoba").Value).Value;

        dbContext.Properties.AddRange(activeProperty, archivedProperty, otherOrgProperty);
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        var currentUser = new FakeCurrentUser(Guid.NewGuid(), orgA.Value, UserRole.Owner);
        var handler = new CreateUnitCommandHandler(dbContext, currentUser);

        var created = await handler.Handle(
            new CreateUnitCommand(activeProperty.Id.Value, " 2A ", 320_000m),
            CancellationToken.None);
        Assert.True(created.IsSuccess);
        Assert.Equal("2A", created.Value.Number);
        Assert.Equal(320_000m, created.Value.MonthlyRent);
        Assert.Equal(UnitStatus.Available, created.Value.Status);

        dbContext.ChangeTracker.Clear();
        var loadedUnit = await dbContext.Units.SingleAsync(u => u.Id == UnitId.From(created.Value.Id));
        Assert.Equal("2A", loadedUnit.Number);
        Assert.Equal(320_000m, loadedUnit.MonthlyRent.Amount);

        var duplicate = await handler.Handle(
            new CreateUnitCommand(activeProperty.Id.Value, "2A", 350_000m),
            CancellationToken.None);
        Assert.Equal(PropertyErrors.DuplicateUnitNumber, duplicate.Error);

        var onArchived = await handler.Handle(
            new CreateUnitCommand(archivedProperty.Id.Value, "1A", 150_000m),
            CancellationToken.None);
        Assert.Equal(PropertyErrors.ArchivedCannotAddUnits, onArchived.Error);

        var onOtherOrg = await handler.Handle(
            new CreateUnitCommand(otherOrgProperty.Id.Value, "1A", 150_000m),
            CancellationToken.None);
        Assert.Equal(PropertyErrors.ArchivedCannotAddUnits, onOtherOrg.Error);

        Assert.Equal(
            PropertyErrors.InvalidUnitNumber,
            (await handler.Handle(new CreateUnitCommand(activeProperty.Id.Value, "   ", 100_000m), CancellationToken.None)).Error);

        Assert.Equal(
            PropertyErrors.InvalidMonthlyRent,
            (await handler.Handle(new CreateUnitCommand(activeProperty.Id.Value, "3A", 0m), CancellationToken.None)).Error);

        Assert.Equal(
            PropertyErrors.InvalidMonthlyRent,
            (await handler.Handle(new CreateUnitCommand(activeProperty.Id.Value, "3A", -50m), CancellationToken.None)).Error);

        Assert.Equal(
            PropertyErrors.InvalidMonthlyRent,
            (await handler.Handle(new CreateUnitCommand(activeProperty.Id.Value, "3A", null), CancellationToken.None)).Error);
    }

    [Fact]
    public async Task UpdateUnit_ShouldValidateInputsAndPersistDetails()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var orgId = OrganizationId.New();

        var property = Property.Create(
            orgId,
            "Torre Norte",
            Address.Create("Sarmiento 500", "Tucumán").Value).Value;
        var unit1 = property.AddUnit("1A", Money.Create(150_000m).Value).Value;
        property.AddUnit("1B", Money.Create(170_000m).Value);

        dbContext.Properties.Add(property);
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        var currentUser = new FakeCurrentUser(Guid.NewGuid(), orgId.Value, UserRole.Owner);
        var handler = new UpdateUnitCommandHandler(dbContext, currentUser);

        Assert.Equal(
            PropertyErrors.NothingToUpdate,
            (await handler.Handle(new UpdateUnitCommand(unit1.Id.Value, null, null, null), CancellationToken.None)).Error);

        Assert.Equal(
            PropertyErrors.CannotAssignOccupiedDirectly,
            (await handler.Handle(new UpdateUnitCommand(unit1.Id.Value, null, null, "OCCUPIED"), CancellationToken.None)).Error);

        Assert.Equal(
            PropertyErrors.CannotAssignOccupiedDirectly,
            (await handler.Handle(new UpdateUnitCommand(unit1.Id.Value, null, null, "INVALID"), CancellationToken.None)).Error);

        Assert.Equal(
            PropertyErrors.DuplicateUnitNumber,
            (await handler.Handle(new UpdateUnitCommand(unit1.Id.Value, "1B", null, null), CancellationToken.None)).Error);

        var updated = await handler.Handle(
            new UpdateUnitCommand(unit1.Id.Value, " 1C ", 185_500m, "MAINTENANCE"),
            CancellationToken.None);
        Assert.True(updated.IsSuccess);
        Assert.Equal("1C", updated.Value.Number);
        Assert.Equal(185_500m, updated.Value.MonthlyRent);
        Assert.Equal(UnitStatus.Maintenance, updated.Value.Status);

        dbContext.ChangeTracker.Clear();
        var reloaded = await dbContext.Units.SingleAsync(u => u.Id == unit1.Id);
        Assert.Equal("1C", reloaded.Number);
        Assert.Equal(185_500m, reloaded.MonthlyRent.Amount);
        Assert.Equal(UnitStatus.Maintenance, reloaded.Status);
    }

    [Fact]
    public async Task UpdateAndArchiveUnit_ShouldBlockStatusChangeWithActiveLeasesOrOpenTickets()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var orgA = OrganizationId.New();
        var orgB = OrganizationId.New();

        var property = Property.Create(
            orgA,
            "Edificio Demo",
            Address.Create("Belgrano 1200", "Tucumán").Value).Value;
        var unit = property.AddUnit("2A", Money.Create(320_000m).Value).Value;
        property.MarkUnitOccupied(unit.Id);

        var otherProperty = Property.Create(
            orgB,
            "Otro",
            Address.Create("San Juan 10", "Salta").Value).Value;
        var otherUnit = otherProperty.AddUnit("1A", Money.Create(100_000m).Value).Value;

        var now = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        var lease = Lease.Create(
            orgA,
            unit.Id,
            UserId.New(),
            now,
            now.AddYears(1),
            unit.MonthlyRent,
            initialStatus: LeaseStatus.Active).Value;

        var ticket = MaintenanceTicket.Create(
            orgA,
            unit.Id,
            UserId.New(),
            "Pérdida de agua",
            "En cocina").Value;

        dbContext.Properties.AddRange(property, otherProperty);
        dbContext.Leases.Add(lease);
        dbContext.MaintenanceTickets.Add(ticket);
        await dbContext.SaveChangesAsync();

        var currentUser = new FakeCurrentUser(Guid.NewGuid(), orgA.Value, UserRole.Owner);
        var updateHandler = new UpdateUnitCommandHandler(dbContext, currentUser);
        var archiveHandler = new ArchiveUnitCommandHandler(dbContext, currentUser);

        var rentOnlyUpdate = await updateHandler.Handle(
            new UpdateUnitCommand(unit.Id.Value, null, 340_000m, null),
            CancellationToken.None);
        Assert.True(rentOnlyUpdate.IsSuccess);
        Assert.Equal(340_000m, rentOnlyUpdate.Value.MonthlyRent);

        var blockedByLease = await archiveHandler.Handle(
            new ArchiveUnitCommand(unit.Id.Value),
            CancellationToken.None);
        Assert.Equal(PropertyErrors.CannotChangeUnitStatusWithActiveLeases, blockedByLease.Error);

        lease.Terminate();
        property.ReleaseUnit(unit.Id);
        await dbContext.SaveChangesAsync();

        var blockedByTicket = await archiveHandler.Handle(
            new ArchiveUnitCommand(unit.Id.Value),
            CancellationToken.None);
        Assert.Equal(PropertyErrors.CannotChangeUnitStatusWithOpenTickets, blockedByTicket.Error);

        Assert.True(ticket.ChangeStatus(TicketStatus.Cancelled).IsSuccess);
        await dbContext.SaveChangesAsync();

        var archived = await archiveHandler.Handle(
            new ArchiveUnitCommand(unit.Id.Value),
            CancellationToken.None);
        Assert.True(archived.IsSuccess);
        Assert.Equal(UnitStatus.Inactive, archived.Value.Status);

        var otherOrgArchive = await archiveHandler.Handle(
            new ArchiveUnitCommand(otherUnit.Id.Value),
            CancellationToken.None);
        Assert.Equal(PropertyErrors.UnitNotFound, otherOrgArchive.Error);
    }
}
