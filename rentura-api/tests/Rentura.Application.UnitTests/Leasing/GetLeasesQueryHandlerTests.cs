using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Leasing.Common;
using Rentura.Application.Features.Leasing.GetLeases;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;

namespace Rentura.Application.UnitTests.Leasing;

public sealed class GetLeasesQueryHandlerTests
{
    [Fact]
    public async Task Handle_AsOwner_ShouldReturnAllOrganizationLeasesOrderedByEndsAtAsc()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        await using var dbContext = TestDbContextFactory.Create(new FakeTimeProvider(now));

        var org = Organization.Create("Rentura Demo", Slug.Create("rentura-demo").Value).Value;
        var otherOrg = Organization.Create("Otra Org", Slug.Create("otra-org").Value).Value;
        dbContext.Organizations.AddRange(org, otherOrg);

        var owner = User.Create(Email.Create("owner@rentura.local").Value, PersonName.Create("Alex Propietario").Value, "hash").Value;
        owner.AddMembership(org.Id, UserRole.Owner, MembershipStatus.Active);

        var firstTenant = User.Create(Email.Create("sam@rentura.local").Value, PersonName.Create("Sam Inquilino").Value, "hash").Value;
        firstTenant.AddMembership(org.Id, UserRole.Tenant, MembershipStatus.Active);

        var secondTenant = User.Create(Email.Create("ana@rentura.local").Value, PersonName.Create("Ana Inquilina").Value, "hash").Value;
        secondTenant.AddMembership(org.Id, UserRole.Tenant, MembershipStatus.Active);

        var otherTenant = User.Create(Email.Create("other@rentura.local").Value, PersonName.Create("Otro Inquilino").Value, "hash").Value;
        otherTenant.AddMembership(otherOrg.Id, UserRole.Tenant, MembershipStatus.Active);
        dbContext.Users.AddRange(owner, firstTenant, secondTenant, otherTenant);

        var property = Property.Create(
            org.Id,
            "Edificio Demo",
            Address.Create("Av. Belgrano 1200", "San Miguel de Tucumán").Value).Value;
        var unit2A = property.AddUnit("2A", Money.Create(320_000m).Value).Value;
        var unit3B = property.AddUnit("3B", Money.Create(350_000m).Value).Value;

        var otherProperty = Property.Create(
            otherOrg.Id,
            "Edificio Ajeno",
            Address.Create("Calle Falsa 123", "Salta").Value).Value;
        var otherUnit = otherProperty.AddUnit("1A", Money.Create(200_000m).Value).Value;
        dbContext.Properties.AddRange(property, otherProperty);

        var laterEndingLease = Lease.Create(
            org.Id,
            unit3B.Id,
            secondTenant.Id,
            now,
            now.AddMonths(24),
            Money.Create(350_000m, Currency.Create("USD").Value).Value,
            Money.Create(700_000m, Currency.Create("USD").Value).Value,
            dueDay: 5,
            AdjustmentIndex.CasaPropia,
            6,
            RoundingRule.TenPesos,
            LeaseStatus.Draft).Value;

        var soonerEndingLease = Lease.Create(
            org.Id,
            unit2A.Id,
            firstTenant.Id,
            now.AddMonths(-2),
            now.AddMonths(10),
            Money.Create(320_000m).Value,
            Money.Create(320_000m).Value,
            dueDay: 10,
            AdjustmentIndex.None,
            null,
            RoundingRule.None,
            LeaseStatus.Active).Value;

        var otherOrgLease = Lease.Create(
            otherOrg.Id,
            otherUnit.Id,
            otherTenant.Id,
            now,
            now.AddMonths(6),
            Money.Create(200_000m).Value).Value;

        dbContext.Leases.AddRange(laterEndingLease, soonerEndingLease, otherOrgLease);
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        var handler = new GetLeasesQueryHandler(
            dbContext,
            new FakeCurrentUser(owner.Id.Value, org.Id.Value, UserRole.Owner));

        var result = await handler.Handle(new GetLeasesQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.Count);

        var first = result.Value[0];
        Assert.Equal(soonerEndingLease.Id.Value, first.Id);
        Assert.Equal(LeaseStatus.Active, first.Status);
        Assert.Equal(320_000m, first.MonthlyRent);
        Assert.Equal("ARS", first.Currency);
        Assert.Equal("2A", first.Unit.Number);
        Assert.Equal("Edificio Demo", first.Unit.PropertyName);
        Assert.Equal("Av. Belgrano 1200", first.Unit.Address);
        Assert.Equal("San Miguel de Tucumán", first.Unit.City);
        Assert.Equal(firstTenant.Id.Value, first.Tenant.Id);
        Assert.Equal("Sam Inquilino", first.Tenant.Name);
        Assert.Equal("sam@rentura.local", first.Tenant.Email);

        var second = result.Value[1];
        Assert.Equal(laterEndingLease.Id.Value, second.Id);
        Assert.Equal(LeaseStatus.Draft, second.Status);
        Assert.Equal("USD", second.Currency);
        Assert.Equal(AdjustmentIndex.CasaPropia, second.AdjustmentIndex);
        Assert.Equal(6, second.AdjustmentFrequencyMonths);
        Assert.Equal(RoundingRule.TenPesos, second.RoundingRule);
    }

    [Fact]
    public async Task Handle_AsTenant_ShouldReturnOnlyOwnLeasesInOrganization()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        await using var dbContext = TestDbContextFactory.Create(new FakeTimeProvider(now));

        var org = Organization.Create("Rentura Demo", Slug.Create("rentura-demo").Value).Value;
        var otherOrg = Organization.Create("Otra Org", Slug.Create("otra-org").Value).Value;
        dbContext.Organizations.AddRange(org, otherOrg);

        var tenant = User.Create(Email.Create("sam@rentura.local").Value, PersonName.Create("Sam Inquilino").Value, "hash").Value;
        tenant.AddMembership(org.Id, UserRole.Tenant, MembershipStatus.Active);
        tenant.AddMembership(otherOrg.Id, UserRole.Tenant, MembershipStatus.Active);

        var anotherTenant = User.Create(Email.Create("ana@rentura.local").Value, PersonName.Create("Ana Inquilina").Value, "hash").Value;
        anotherTenant.AddMembership(org.Id, UserRole.Tenant, MembershipStatus.Active);
        dbContext.Users.AddRange(tenant, anotherTenant);

        var property = Property.Create(org.Id, "Edificio Demo", Address.Create("Av. Belgrano 1200", "Tucumán").Value).Value;
        var unitA = property.AddUnit("2A", Money.Create(300_000m).Value).Value;
        var unitB = property.AddUnit("3B", Money.Create(350_000m).Value).Value;

        var otherProperty = Property.Create(otherOrg.Id, "Edificio Sur", Address.Create("Calle 1", "Salta").Value).Value;
        var otherUnit = otherProperty.AddUnit("1A", Money.Create(250_000m).Value).Value;
        dbContext.Properties.AddRange(property, otherProperty);

        var ownLease = Lease.Create(org.Id, unitA.Id, tenant.Id, now, now.AddYears(1), unitA.MonthlyRent, initialStatus: LeaseStatus.Active).Value;
        var otherTenantLease = Lease.Create(org.Id, unitB.Id, anotherTenant.Id, now, now.AddYears(1), unitB.MonthlyRent, initialStatus: LeaseStatus.Active).Value;
        var otherOrgLease = Lease.Create(otherOrg.Id, otherUnit.Id, tenant.Id, now, now.AddYears(1), otherUnit.MonthlyRent, initialStatus: LeaseStatus.Active).Value;

        dbContext.Leases.AddRange(ownLease, otherTenantLease, otherOrgLease);
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        var handler = new GetLeasesQueryHandler(
            dbContext,
            new FakeCurrentUser(tenant.Id.Value, org.Id.Value, UserRole.Tenant));

        var result = await handler.Handle(new GetLeasesQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var returned = Assert.Single(result.Value);
        Assert.Equal(ownLease.Id.Value, returned.Id);
        Assert.Equal(tenant.Id.Value, returned.Tenant.Id);
    }

    [Fact]
    public async Task Handle_WhenUnauthenticatedOrInvalidRole_ShouldFail()
    {
        await using var dbContext = TestDbContextFactory.Create();

        var unauthenticatedHandler = new GetLeasesQueryHandler(dbContext, new FakeCurrentUser());
        var unauthResult = await unauthenticatedHandler.Handle(new GetLeasesQuery(), CancellationToken.None);
        Assert.Equal(LeasingErrors.Unauthenticated, unauthResult.Error);

        var invalidRoleHandler = new GetLeasesQueryHandler(
            dbContext,
            new FakeCurrentUser(Guid.NewGuid(), Guid.NewGuid(), default));
        var forbiddenResult = await invalidRoleHandler.Handle(new GetLeasesQuery(), CancellationToken.None);
        Assert.Equal(LeasingErrors.Forbidden, forbiddenResult.Error);
    }
}
