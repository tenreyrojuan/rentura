using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Leasing.Common;
using Rentura.Application.Features.Leasing.CreateLease;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;

namespace Rentura.Application.UnitTests.Leasing;

public sealed class CreateLeaseCommandHandlerTests
{
    [Fact]
    public async Task Handle_WithActiveStatusAndValidInputs_ShouldCreateLeaseAndOccupyUnit()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        await using var dbContext = TestDbContextFactory.Create(new FakeTimeProvider(now));

        var (org, owner, tenant, property, unit) = await SeedOrganizationAsync(dbContext);
        dbContext.ChangeTracker.Clear();

        var handler = new CreateLeaseCommandHandler(
            dbContext,
            new FakeCurrentUser(owner.Id.Value, org.Id.Value, UserRole.Owner));

        var result = await handler.Handle(
            new CreateLeaseCommand(
                unit.Id.Value.ToString(),
                tenant.Id.Value.ToString(),
                "2026-12-01T00:00:00.000Z",
                "2027-12-01T00:00:00.000Z",
                320_000m,
                640_000m,
                "USD",
                5,
                "ICL",
                6,
                "WHOLE_PESO",
                "ACTIVE"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(LeaseStatus.Active, result.Value.Status);
        Assert.Equal(320_000m, result.Value.MonthlyRent);
        Assert.Equal(640_000m, result.Value.Deposit);
        Assert.Equal("USD", result.Value.Currency);
        Assert.Equal(5, result.Value.DueDay);
        Assert.Equal(AdjustmentIndex.Icl, result.Value.AdjustmentIndex);
        Assert.Equal(6, result.Value.AdjustmentFrequencyMonths);
        Assert.Equal(RoundingRule.WholePeso, result.Value.RoundingRule);
        Assert.Equal(unit.Id.Value, result.Value.Unit.Id);
        Assert.Equal("2A", result.Value.Unit.Number);
        Assert.Equal(tenant.Id.Value, result.Value.Tenant.Id);

        var reloadedUnit = await dbContext.Units.SingleAsync(u => u.Id == unit.Id);
        Assert.Equal(UnitStatus.Occupied, reloadedUnit.Status);
    }

    [Fact]
    public async Task Handle_WithDraftDefaults_ShouldCreateDraftLeaseAndKeepUnitAvailable()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        await using var dbContext = TestDbContextFactory.Create(new FakeTimeProvider(now));

        var (org, owner, tenant, _, unit) = await SeedOrganizationAsync(dbContext);
        dbContext.ChangeTracker.Clear();

        var handler = new CreateLeaseCommandHandler(
            dbContext,
            new FakeCurrentUser(owner.Id.Value, org.Id.Value, UserRole.Owner));

        var result = await handler.Handle(
            new CreateLeaseCommand(
                unit.Id.Value.ToString(),
                tenant.Id.Value.ToString(),
                "2027-01-01T00:00:00.000Z",
                "2028-01-01T00:00:00.000Z",
                320_000m,
                null,
                null,
                null,
                null,
                null,
                null,
                null),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(LeaseStatus.Draft, result.Value.Status);
        Assert.Equal(0m, result.Value.Deposit);
        Assert.Equal("ARS", result.Value.Currency);
        Assert.Equal(Lease.DefaultDueDay, result.Value.DueDay);
        Assert.Equal(AdjustmentIndex.None, result.Value.AdjustmentIndex);
        Assert.Null(result.Value.AdjustmentFrequencyMonths);
        Assert.Equal(RoundingRule.None, result.Value.RoundingRule);

        var reloadedUnit = await dbContext.Units.SingleAsync(u => u.Id == unit.Id);
        Assert.Equal(UnitStatus.Available, reloadedUnit.Status);
    }

    [Fact]
    public async Task Handle_WhenActiveLeaseOverlaps_ShouldReturnConflictWithoutPersisting()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        await using var dbContext = TestDbContextFactory.Create(new FakeTimeProvider(now));

        var (org, owner, tenant, _, unit) = await SeedOrganizationAsync(dbContext);

        var existingLease = Lease.Create(
            org.Id,
            unit.Id,
            tenant.Id,
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero),
            Money.Create(300_000m).Value,
            initialStatus: LeaseStatus.Active).Value;
        dbContext.Leases.Add(existingLease);
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        var handler = new CreateLeaseCommandHandler(
            dbContext,
            new FakeCurrentUser(owner.Id.Value, org.Id.Value, UserRole.Owner));

        var boundaryOverlap = await handler.Handle(
            new CreateLeaseCommand(
                unit.Id.Value.ToString(),
                tenant.Id.Value.ToString(),
                "2026-12-31T00:00:00.000Z",
                "2027-12-31T00:00:00.000Z",
                320_000m,
                null,
                null,
                null,
                null,
                null,
                null,
                "ACTIVE"),
            CancellationToken.None);

        Assert.True(boundaryOverlap.IsFailure);
        Assert.Equal(LeaseErrors.ActiveLeaseOverlap, boundaryOverlap.Error);

        var nonOverlapping = await handler.Handle(
            new CreateLeaseCommand(
                unit.Id.Value.ToString(),
                tenant.Id.Value.ToString(),
                "2027-01-01T00:00:00.000Z",
                "2027-12-31T00:00:00.000Z",
                320_000m,
                null,
                null,
                null,
                null,
                null,
                null,
                "ACTIVE"),
            CancellationToken.None);

        Assert.True(nonOverlapping.IsSuccess);

        var overlappingDraft = await handler.Handle(
            new CreateLeaseCommand(
                unit.Id.Value.ToString(),
                tenant.Id.Value.ToString(),
                "2026-06-01T00:00:00.000Z",
                "2026-09-01T00:00:00.000Z",
                320_000m,
                null,
                null,
                null,
                null,
                null,
                null,
                "DRAFT"),
            CancellationToken.None);

        Assert.True(overlappingDraft.IsSuccess);
    }

    [Fact]
    public async Task Handle_WhenUnitOrTenantInvalidForOrganization_ShouldReturnNotFound()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        await using var dbContext = TestDbContextFactory.Create(new FakeTimeProvider(now));

        var (org, owner, tenant, property, unit) = await SeedOrganizationAsync(dbContext);
        var inactiveUnit = property.AddUnit("3B", Money.Create(280_000m).Value).Value;
        property.ArchiveUnit(inactiveUnit.Id, hasActiveLeases: false, hasOpenTickets: false);

        var inactiveProperty = Property.Create(org.Id, "Edificio Archivado", Address.Create("Calle 3", "Tucumán").Value).Value;
        var archivedPropertyUnit = inactiveProperty.AddUnit("4C", Money.Create(290_000m).Value).Value;
        inactiveProperty.Archive(hasActiveLeases: false);

        var otherOrg = Organization.Create("Otra Org", Slug.Create("otra-org").Value).Value;
        var otherOrgProperty = Property.Create(otherOrg.Id, "Otro Edificio", Address.Create("Calle 2", "Salta").Value).Value;
        var otherOrgUnit = otherOrgProperty.AddUnit("1A", Money.Create(200_000m).Value).Value;
        dbContext.Organizations.Add(otherOrg);
        dbContext.Properties.AddRange(inactiveProperty, otherOrgProperty);

        var suspendedTenant = User.Create(Email.Create("susp@rentura.local").Value, PersonName.Create("Suspendido").Value, "hash").Value;
        suspendedTenant.AddMembership(org.Id, UserRole.Tenant, MembershipStatus.Suspended);
        dbContext.Users.Add(suspendedTenant);
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        var handler = new CreateLeaseCommandHandler(
            dbContext,
            new FakeCurrentUser(owner.Id.Value, org.Id.Value, UserRole.Owner));

        var inactiveUnitResult = await handler.Handle(
            new CreateLeaseCommand(
                inactiveUnit.Id.Value.ToString(),
                tenant.Id.Value.ToString(),
                "2026-12-01T00:00:00.000Z",
                "2027-12-01T00:00:00.000Z",
                300_000m,
                null,
                null,
                null,
                null,
                null,
                null,
                null),
            CancellationToken.None);
        Assert.Equal(LeasingErrors.UnitNotAvailable, inactiveUnitResult.Error);

        var inactivePropertyResult = await handler.Handle(
            new CreateLeaseCommand(
                archivedPropertyUnit.Id.Value.ToString(),
                tenant.Id.Value.ToString(),
                "2026-12-01T00:00:00.000Z",
                "2027-12-01T00:00:00.000Z",
                300_000m,
                null,
                null,
                null,
                null,
                null,
                null,
                null),
            CancellationToken.None);
        Assert.Equal(LeasingErrors.UnitNotAvailable, inactivePropertyResult.Error);

        var crossOrgUnitResult = await handler.Handle(
            new CreateLeaseCommand(
                otherOrgUnit.Id.Value.ToString(),
                tenant.Id.Value.ToString(),
                "2026-12-01T00:00:00.000Z",
                "2027-12-01T00:00:00.000Z",
                300_000m,
                null,
                null,
                null,
                null,
                null,
                null,
                null),
            CancellationToken.None);
        Assert.Equal(LeasingErrors.UnitNotAvailable, crossOrgUnitResult.Error);

        var suspendedTenantResult = await handler.Handle(
            new CreateLeaseCommand(
                unit.Id.Value.ToString(),
                suspendedTenant.Id.Value.ToString(),
                "2026-12-01T00:00:00.000Z",
                "2027-12-01T00:00:00.000Z",
                300_000m,
                null,
                null,
                null,
                null,
                null,
                null,
                null),
            CancellationToken.None);
        Assert.Equal(LeasingErrors.TenantNotInOrganization, suspendedTenantResult.Error);

        var ownerAsTenantResult = await handler.Handle(
            new CreateLeaseCommand(
                unit.Id.Value.ToString(),
                owner.Id.Value.ToString(),
                "2026-12-01T00:00:00.000Z",
                "2027-12-01T00:00:00.000Z",
                300_000m,
                null,
                null,
                null,
                null,
                null,
                null,
                null),
            CancellationToken.None);
        Assert.Equal(LeasingErrors.TenantNotInOrganization, ownerAsTenantResult.Error);
    }

    [Fact]
    public async Task Handle_WithValidationErrorsOrTenantRole_ShouldReturnExpectedErrors()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var orgId = OrganizationId.New();
        var unitId = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid().ToString();

        var tenantHandler = new CreateLeaseCommandHandler(
            dbContext,
            new FakeCurrentUser(Guid.NewGuid(), orgId.Value, UserRole.Tenant));

        var forbiddenResult = await tenantHandler.Handle(
            new CreateLeaseCommand(unitId, tenantId, "2026-12-01", "2027-12-01", 100m, null, null, null, null, null, null, null),
            CancellationToken.None);
        Assert.Equal(LeasingErrors.OwnerRoleRequired, forbiddenResult.Error);

        var ownerHandler = new CreateLeaseCommandHandler(
            dbContext,
            new FakeCurrentUser(Guid.NewGuid(), orgId.Value, UserRole.Owner));

        Assert.Equal(
            LeaseErrors.InvalidUnit,
            (await ownerHandler.Handle(new CreateLeaseCommand("", tenantId, "2026-12-01", "2027-12-01", 100m, null, null, null, null, null, null, null), CancellationToken.None)).Error);

        Assert.Equal(
            LeaseErrors.InvalidTenant,
            (await ownerHandler.Handle(new CreateLeaseCommand(unitId, "bad", "2026-12-01", "2027-12-01", 100m, null, null, null, null, null, null, null), CancellationToken.None)).Error);

        Assert.Equal(
            LeaseErrors.InvalidDates,
            (await ownerHandler.Handle(new CreateLeaseCommand(unitId, tenantId, "bad-date", "2027-12-01", 100m, null, null, null, null, null, null, null), CancellationToken.None)).Error);

        Assert.Equal(
            LeaseErrors.InvalidMonthlyRent,
            (await ownerHandler.Handle(new CreateLeaseCommand(unitId, tenantId, "2026-12-01", "2027-12-01", -10m, null, null, null, null, null, null, null), CancellationToken.None)).Error);

        Assert.Equal(
            LeaseErrors.InvalidDeposit,
            (await ownerHandler.Handle(new CreateLeaseCommand(unitId, tenantId, "2026-12-01", "2027-12-01", 100m, -1m, null, null, null, null, null, null), CancellationToken.None)).Error);

        Assert.Equal(
            CommonErrors.CurrencyInvalid,
            (await ownerHandler.Handle(new CreateLeaseCommand(unitId, tenantId, "2026-12-01", "2027-12-01", 100m, 0m, "AR", null, null, null, null, null), CancellationToken.None)).Error);

        Assert.Equal(
            LeaseErrors.InvalidDueDay,
            (await ownerHandler.Handle(new CreateLeaseCommand(unitId, tenantId, "2026-12-01", "2027-12-01", 100m, 0m, "ARS", 29, null, null, null, null), CancellationToken.None)).Error);

        Assert.Equal(
            LeaseErrors.InvalidAdjustmentConfiguration,
            (await ownerHandler.Handle(new CreateLeaseCommand(unitId, tenantId, "2026-12-01", "2027-12-01", 100m, 0m, "ARS", 10, "BAD", null, null, null), CancellationToken.None)).Error);

        Assert.Equal(
            LeaseErrors.InvalidAdjustmentFrequency,
            (await ownerHandler.Handle(new CreateLeaseCommand(unitId, tenantId, "2026-12-01", "2027-12-01", 100m, 0m, "ARS", 10, "ICL", 5, null, null), CancellationToken.None)).Error);

        Assert.Equal(
            LeaseErrors.InvalidAdjustmentConfiguration,
            (await ownerHandler.Handle(new CreateLeaseCommand(unitId, tenantId, "2026-12-01", "2027-12-01", 100m, 0m, "ARS", 10, "NONE", null, "BAD", null), CancellationToken.None)).Error);

        Assert.Equal(
            LeaseErrors.InvalidInitialStatus,
            (await ownerHandler.Handle(new CreateLeaseCommand(unitId, tenantId, "2026-12-01", "2027-12-01", 100m, 0m, "ARS", 10, "NONE", null, "NONE", "EXPIRED"), CancellationToken.None)).Error);
    }

    private static async Task<(Organization Org, User Owner, User Tenant, Property Property, Unit Unit)> SeedOrganizationAsync(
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
        var unit = property.AddUnit("2A", Money.Create(320_000m).Value).Value;
        dbContext.Properties.Add(property);

        await dbContext.SaveChangesAsync();
        return (org, owner, tenant, property, unit);
    }
}
