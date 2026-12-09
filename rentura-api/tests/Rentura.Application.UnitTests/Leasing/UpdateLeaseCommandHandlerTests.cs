using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Leasing.Common;
using Rentura.Application.Features.Leasing.UpdateLease;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;

namespace Rentura.Application.UnitTests.Leasing;

public sealed class UpdateLeaseCommandHandlerTests
{
    [Fact]
    public async Task Handle_WhenActivatingDraftLease_ShouldOccupyUnitAndUpdateTerms()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        await using var dbContext = TestDbContextFactory.Create(new FakeTimeProvider(now));

        var (org, owner, tenant, _, unit) = await SeedAsync(dbContext);
        var lease = Lease.Create(
            org.Id,
            unit.Id,
            tenant.Id,
            now,
            now.AddYears(1),
            Money.Create(300_000m).Value,
            Money.Create(300_000m).Value,
            dueDay: 10,
            AdjustmentIndex.Icl,
            6,
            RoundingRule.TenPesos,
            LeaseStatus.Draft).Value;
        dbContext.Leases.Add(lease);
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        var handler = new UpdateLeaseCommandHandler(
            dbContext,
            new FakeCurrentUser(owner.Id.Value, org.Id.Value, UserRole.Owner));

        var result = await handler.Handle(
            new UpdateLeaseCommand(
                lease.Id.Value,
                null,
                null,
                350_000m,
                null,
                "USD",
                null,
                "NONE",
                null,
                null,
                "ACTIVE"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(LeaseStatus.Active, result.Value.Status);
        Assert.Equal(350_000m, result.Value.MonthlyRent);
        Assert.Equal(300_000m, result.Value.Deposit);
        Assert.Equal("USD", result.Value.Currency);
        Assert.Equal(AdjustmentIndex.None, result.Value.AdjustmentIndex);
        Assert.Null(result.Value.AdjustmentFrequencyMonths);

        var reloadedUnit = await dbContext.Units.SingleAsync(u => u.Id == unit.Id);
        Assert.Equal(UnitStatus.Occupied, reloadedUnit.Status);
    }

    [Fact]
    public async Task Handle_WhenTerminatingActiveLease_ShouldReleaseUnitOnlyIfNoOtherActiveLeaseExists()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        await using var dbContext = TestDbContextFactory.Create(new FakeTimeProvider(now));

        var (org, owner, tenant, property, unit) = await SeedAsync(dbContext);
        property.MarkUnitOccupied(unit.Id);

        var currentLease = Lease.Create(
            org.Id,
            unit.Id,
            tenant.Id,
            now,
            now.AddMonths(6),
            Money.Create(300_000m).Value,
            initialStatus: LeaseStatus.Active).Value;
        var nextLease = Lease.Create(
            org.Id,
            unit.Id,
            tenant.Id,
            now.AddMonths(7),
            now.AddMonths(18),
            Money.Create(340_000m).Value,
            initialStatus: LeaseStatus.Active).Value;

        dbContext.Leases.AddRange(currentLease, nextLease);
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        var handler = new UpdateLeaseCommandHandler(
            dbContext,
            new FakeCurrentUser(owner.Id.Value, org.Id.Value, UserRole.Owner));

        var firstTerminate = await handler.Handle(
            new UpdateLeaseCommand(currentLease.Id.Value, null, null, null, null, null, null, null, null, null, "TERMINATED"),
            CancellationToken.None);

        Assert.True(firstTerminate.IsSuccess);
        Assert.Equal(LeaseStatus.Terminated, firstTerminate.Value.Status);
        Assert.Equal(UnitStatus.Occupied, (await dbContext.Units.SingleAsync(u => u.Id == unit.Id)).Status);

        var secondTerminate = await handler.Handle(
            new UpdateLeaseCommand(nextLease.Id.Value, null, null, null, null, null, null, null, null, null, "TERMINATED"),
            CancellationToken.None);

        Assert.True(secondTerminate.IsSuccess);
        Assert.Equal(LeaseStatus.Terminated, secondTerminate.Value.Status);
        Assert.Equal(UnitStatus.Available, (await dbContext.Units.SingleAsync(u => u.Id == unit.Id)).Status);
    }

    [Fact]
    public async Task Handle_WhenOverlappingOrTerminatedOrInvalid_ShouldReject()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        await using var dbContext = TestDbContextFactory.Create(new FakeTimeProvider(now));

        var (org, owner, tenant, property, unit) = await SeedAsync(dbContext);
        property.MarkUnitOccupied(unit.Id);

        var activeLease = Lease.Create(
            org.Id,
            unit.Id,
            tenant.Id,
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero),
            Money.Create(300_000m).Value,
            initialStatus: LeaseStatus.Active).Value;

        var futureActiveLease = Lease.Create(
            org.Id,
            unit.Id,
            tenant.Id,
            new DateTimeOffset(2027, 2, 1, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2027, 12, 31, 0, 0, 0, TimeSpan.Zero),
            Money.Create(340_000m).Value,
            initialStatus: LeaseStatus.Active).Value;

        var overlappingDraft = Lease.Create(
            org.Id,
            unit.Id,
            tenant.Id,
            new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2027, 1, 15, 0, 0, 0, TimeSpan.Zero),
            Money.Create(320_000m).Value,
            initialStatus: LeaseStatus.Draft).Value;

        var terminatedLease = Lease.Create(
            org.Id,
            unit.Id,
            tenant.Id,
            new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2025, 12, 31, 0, 0, 0, TimeSpan.Zero),
            Money.Create(250_000m).Value,
            initialStatus: LeaseStatus.Draft).Value;
        terminatedLease.Terminate();

        dbContext.Leases.AddRange(activeLease, futureActiveLease, overlappingDraft, terminatedLease);
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        var handler = new UpdateLeaseCommandHandler(
            dbContext,
            new FakeCurrentUser(owner.Id.Value, org.Id.Value, UserRole.Owner));

        var emptyResult = await handler.Handle(
            new UpdateLeaseCommand(activeLease.Id.Value, null, null, null, null, null, null, null, null, null, null),
            CancellationToken.None);
        Assert.Equal(LeasingErrors.NothingToUpdate, emptyResult.Error);

        var oneDateResult = await handler.Handle(
            new UpdateLeaseCommand(activeLease.Id.Value, "2026-02-01T00:00:00.000Z", null, null, null, null, null, null, null, null, null),
            CancellationToken.None);
        Assert.Equal(LeasingErrors.BothDatesRequired, oneDateResult.Error);

        var expiredStatusResult = await handler.Handle(
            new UpdateLeaseCommand(activeLease.Id.Value, null, null, null, null, null, null, null, null, null, "EXPIRED"),
            CancellationToken.None);
        Assert.Equal(LeaseErrors.InvalidStatus, expiredStatusResult.Error);

        var terminatedEditResult = await handler.Handle(
            new UpdateLeaseCommand(terminatedLease.Id.Value, null, null, 280_000m, null, null, null, null, null, null, null),
            CancellationToken.None);
        Assert.Equal(LeaseErrors.TerminatedCannotBeModified, terminatedEditResult.Error);

        var activateDraftConflict = await handler.Handle(
            new UpdateLeaseCommand(overlappingDraft.Id.Value, null, null, null, null, null, null, null, null, null, "ACTIVE"),
            CancellationToken.None);
        Assert.Equal(LeaseErrors.ActiveLeaseOverlap, activateDraftConflict.Error);

        var expandActiveOverlap = await handler.Handle(
            new UpdateLeaseCommand(
                activeLease.Id.Value,
                "2026-01-01T00:00:00.000Z",
                "2027-03-01T00:00:00.000Z",
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null),
            CancellationToken.None);
        Assert.Equal(LeaseErrors.ActiveLeaseOverlap, expandActiveOverlap.Error);

        var revertToDraft = await handler.Handle(
            new UpdateLeaseCommand(activeLease.Id.Value, null, null, null, null, null, null, null, null, null, "DRAFT"),
            CancellationToken.None);
        Assert.Equal(LeaseErrors.CannotRevertToDraft, revertToDraft.Error);

        var otherOrgHandler = new UpdateLeaseCommandHandler(
            dbContext,
            new FakeCurrentUser(owner.Id.Value, Guid.NewGuid(), UserRole.Owner));
        var crossOrgResult = await otherOrgHandler.Handle(
            new UpdateLeaseCommand(activeLease.Id.Value, null, null, 310_000m, null, null, null, null, null, null, null),
            CancellationToken.None);
        Assert.Equal(LeasingErrors.NotFound, crossOrgResult.Error);

        var tenantHandler = new UpdateLeaseCommandHandler(
            dbContext,
            new FakeCurrentUser(tenant.Id.Value, org.Id.Value, UserRole.Tenant));
        var forbiddenResult = await tenantHandler.Handle(
            new UpdateLeaseCommand(activeLease.Id.Value, null, null, 310_000m, null, null, null, null, null, null, null),
            CancellationToken.None);
        Assert.Equal(LeasingErrors.OwnerRoleRequired, forbiddenResult.Error);
    }

    [Fact]
    public async Task Handle_WhenActivatingDraftOnArchivedUnit_ShouldReturnConflictWithoutPersisting()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        await using var dbContext = TestDbContextFactory.Create(new FakeTimeProvider(now));

        var (org, owner, tenant, property, unit) = await SeedAsync(dbContext);
        var draftLease = Lease.Create(
            org.Id,
            unit.Id,
            tenant.Id,
            now,
            now.AddYears(1),
            Money.Create(300_000m).Value,
            initialStatus: LeaseStatus.Draft).Value;
        dbContext.Leases.Add(draftLease);
        property.ArchiveUnit(unit.Id, hasActiveLeases: false, hasOpenTickets: false);
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        var handler = new UpdateLeaseCommandHandler(
            dbContext,
            new FakeCurrentUser(owner.Id.Value, org.Id.Value, UserRole.Owner));

        var result = await handler.Handle(
            new UpdateLeaseCommand(draftLease.Id.Value, null, null, null, null, null, null, null, null, null, "ACTIVE"),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(PropertyErrors.UnitInactiveCannotBeOccupied, result.Error);
        var persistedLease = await dbContext.Leases.SingleAsync(l => l.Id == draftLease.Id);
        Assert.Equal(LeaseStatus.Draft, persistedLease.Status);
    }

    private static async Task<(Organization Org, User Owner, User Tenant, Property Property, Unit Unit)> SeedAsync(
        Rentura.Persistence.RenturaDbContext dbContext)
    {
        var org = Organization.Create("Rentura Demo", Slug.Create("rentura-demo").Value).Value;
        dbContext.Organizations.Add(org);

        var owner = User.Create(Email.Create("owner@rentura.local").Value, PersonName.Create("Alex Propietario").Value, "hash").Value;
        owner.AddMembership(org.Id, UserRole.Owner, MembershipStatus.Active);

        var tenant = User.Create(Email.Create("sam@rentura.local").Value, PersonName.Create("Sam Inquilino").Value, "hash").Value;
        tenant.AddMembership(org.Id, UserRole.Tenant, MembershipStatus.Active);
        dbContext.Users.AddRange(owner, tenant);

        var property = Property.Create(org.Id, "Edificio Demo", Address.Create("Av. Belgrano 1200", "Tucumán").Value).Value;
        var unit = property.AddUnit("2A", Money.Create(300_000m).Value).Value;
        dbContext.Properties.Add(property);

        await dbContext.SaveChangesAsync();
        return (org, owner, tenant, property, unit);
    }
}
