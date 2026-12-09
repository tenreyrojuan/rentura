using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Tenants.Common;
using Rentura.Application.Features.Tenants.ListTenants;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;

namespace Rentura.Application.UnitTests.Tenants;

public sealed class ListTenantsQueryHandlerTests
{
    [Fact]
    public async Task Handle_WhenUnauthenticated_ShouldReturnUnauthorized()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var handler = new ListTenantsQueryHandler(dbContext, new FakeCurrentUser());

        var result = await handler.Handle(new ListTenantsQuery(), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(TenantErrors.Unauthorized, result.Error);
    }

    [Fact]
    public async Task Handle_ShouldFilterByOrganizationAndTenantRoleOrderByJoinedAtDescAndCountActiveLeases()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var orgA = Organization.Create("Org A", Slug.Create("org-a").Value).Value;
        var orgB = Organization.Create("Org B", Slug.Create("org-b").Value).Value;
        dbContext.Organizations.AddRange(orgA, orgB);

        var owner = User.Create(
            Email.Create("owner@rentura.local").Value,
            PersonName.Create("Alex Propietario").Value).Value;
        owner.AddMembership(orgA.Id, UserRole.Owner, MembershipStatus.Active);

        var firstTenant = User.Create(
            Email.Create("primero@rentura.local").Value,
            PersonName.Create("Primero Inquilino").Value).Value;
        firstTenant.AddMembership(orgA.Id, UserRole.Tenant, MembershipStatus.Active);
        firstTenant.AddMembership(orgB.Id, UserRole.Tenant, MembershipStatus.Active);

        dbContext.Users.AddRange(owner, firstTenant);
        await dbContext.SaveChangesAsync();

        timeProvider.Advance(TimeSpan.FromHours(2));

        var secondTenant = User.Create(
            Email.Create("segundo@rentura.local").Value,
            PersonName.Create("Segundo Inquilino").Value).Value;
        secondTenant.AddMembership(orgA.Id, UserRole.Tenant, MembershipStatus.Suspended);

        var otherOrgTenant = User.Create(
            Email.Create("otro@rentura.local").Value,
            PersonName.Create("Otro Inquilino").Value).Value;
        otherOrgTenant.AddMembership(orgB.Id, UserRole.Tenant, MembershipStatus.Active);

        dbContext.Users.AddRange(secondTenant, otherOrgTenant);

        var propA = Property.Create(
            orgA.Id,
            "Edificio A",
            Address.Create("Calle 1", "Tucumán").Value).Value;
        var unitA1 = propA.AddUnit("1A", Money.Create(100_000m).Value).Value;
        var unitA2 = propA.AddUnit("1B", Money.Create(120_000m).Value).Value;
        var unitA3 = propA.AddUnit("1C", Money.Create(130_000m).Value).Value;

        var propB = Property.Create(
            orgB.Id,
            "Edificio B",
            Address.Create("Calle 2", "Salta").Value).Value;
        var unitB1 = propB.AddUnit("2A", Money.Create(150_000m).Value).Value;

        dbContext.Properties.AddRange(propA, propB);

        var activeLeaseA1 = Lease.Create(
            orgA.Id,
            unitA1.Id,
            firstTenant.Id,
            now,
            now.AddYears(1),
            unitA1.MonthlyRent,
            initialStatus: LeaseStatus.Active).Value;

        var activeLeaseA2 = Lease.Create(
            orgA.Id,
            unitA2.Id,
            firstTenant.Id,
            now,
            now.AddYears(1),
            unitA2.MonthlyRent,
            initialStatus: LeaseStatus.Active).Value;

        var draftLeaseA3 = Lease.Create(
            orgA.Id,
            unitA3.Id,
            firstTenant.Id,
            now,
            now.AddYears(1),
            unitA3.MonthlyRent,
            initialStatus: LeaseStatus.Draft).Value;

        var terminatedLease = Lease.Create(
            orgA.Id,
            unitA3.Id,
            secondTenant.Id,
            now.AddMonths(-6),
            now.AddMonths(6),
            unitA3.MonthlyRent,
            initialStatus: LeaseStatus.Active).Value;
        terminatedLease.Terminate();

        var activeLeaseOrgB = Lease.Create(
            orgB.Id,
            unitB1.Id,
            firstTenant.Id,
            now,
            now.AddYears(1),
            unitB1.MonthlyRent,
            initialStatus: LeaseStatus.Active).Value;

        dbContext.Leases.AddRange(
            activeLeaseA1,
            activeLeaseA2,
            draftLeaseA3,
            terminatedLease,
            activeLeaseOrgB);
        await dbContext.SaveChangesAsync();

        var handler = new ListTenantsQueryHandler(
            dbContext,
            new FakeCurrentUser(owner.Id, orgA.Id, UserRole.Owner));

        var result = await handler.Handle(new ListTenantsQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.Count);

        Assert.Equal(secondTenant.Id.Value, result.Value[0].Id);
        Assert.Equal("Segundo Inquilino", result.Value[0].Name);
        Assert.Equal("segundo@rentura.local", result.Value[0].Email);
        Assert.Equal(MembershipStatus.Suspended, result.Value[0].Status);
        Assert.Equal(0, result.Value[0].ActiveLeaseCount);

        Assert.Equal(firstTenant.Id.Value, result.Value[1].Id);
        Assert.Equal("Primero Inquilino", result.Value[1].Name);
        Assert.Equal("primero@rentura.local", result.Value[1].Email);
        Assert.Equal(MembershipStatus.Active, result.Value[1].Status);
        Assert.Equal(2, result.Value[1].ActiveLeaseCount);
        Assert.Equal(now, result.Value[1].JoinedAt);
    }

    [Fact]
    public async Task Handle_WhenOrganizationHasNoTenants_ShouldReturnEmptyList()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var org = Organization.Create("Vacía", Slug.Create("vacia").Value).Value;
        dbContext.Organizations.Add(org);
        await dbContext.SaveChangesAsync();

        var handler = new ListTenantsQueryHandler(
            dbContext,
            new FakeCurrentUser(Guid.NewGuid(), org.Id, UserRole.Owner));

        var result = await handler.Handle(new ListTenantsQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value);
    }
}
