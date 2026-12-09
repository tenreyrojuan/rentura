using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Leasing.Common;
using Rentura.Application.Features.Leasing.TerminateLease;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;

namespace Rentura.Application.UnitTests.Leasing;

public sealed class TerminateLeaseCommandHandlerTests
{
    [Fact]
    public async Task Handle_WhenActiveLeaseTerminated_ShouldTerminateAndReleaseUnit()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        await using var dbContext = TestDbContextFactory.Create(new FakeTimeProvider(now));

        var org = Organization.Create("Rentura Demo", Slug.Create("rentura-demo").Value).Value;
        dbContext.Organizations.Add(org);

        var owner = User.Create(Email.Create("owner@rentura.local").Value, PersonName.Create("Alex Propietario").Value, "hash").Value;
        owner.AddMembership(org.Id, UserRole.Owner, MembershipStatus.Active);

        var tenant = User.Create(Email.Create("sam@rentura.local").Value, PersonName.Create("Sam Inquilino").Value, "hash").Value;
        tenant.AddMembership(org.Id, UserRole.Tenant, MembershipStatus.Active);
        dbContext.Users.AddRange(owner, tenant);

        var property = Property.Create(
            org.Id,
            "Edificio Demo",
            Address.Create("Av. Belgrano 1200", "Tucumán").Value).Value;
        var unit = property.AddUnit("2A", Money.Create(320_000m).Value).Value;
        property.MarkUnitOccupied(unit.Id);
        dbContext.Properties.Add(property);

        var lease = Lease.Create(
            org.Id,
            unit.Id,
            tenant.Id,
            now,
            now.AddYears(1),
            unit.MonthlyRent,
            initialStatus: LeaseStatus.Active).Value;
        dbContext.Leases.Add(lease);
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        var handler = new TerminateLeaseCommandHandler(
            dbContext,
            new FakeCurrentUser(owner.Id.Value, org.Id.Value, UserRole.Owner));

        var result = await handler.Handle(new TerminateLeaseCommand(lease.Id.Value), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(LeaseStatus.Terminated, result.Value.Status);
        Assert.Equal(UnitStatus.Available, (await dbContext.Units.SingleAsync(u => u.Id == unit.Id)).Status);

        var secondAttempt = await handler.Handle(new TerminateLeaseCommand(lease.Id.Value), CancellationToken.None);
        Assert.Equal(LeaseErrors.TerminatedCannotBeModified, secondAttempt.Error);
    }

    [Fact]
    public async Task Handle_WhenTenantOrCrossOrganizationOrNotFound_ShouldFail()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        await using var dbContext = TestDbContextFactory.Create(new FakeTimeProvider(now));

        var org = Organization.Create("Rentura Demo", Slug.Create("rentura-demo").Value).Value;
        dbContext.Organizations.Add(org);

        var tenant = User.Create(Email.Create("sam@rentura.local").Value, PersonName.Create("Sam Inquilino").Value, "hash").Value;
        tenant.AddMembership(org.Id, UserRole.Tenant, MembershipStatus.Active);
        dbContext.Users.Add(tenant);

        var property = Property.Create(
            org.Id,
            "Edificio Demo",
            Address.Create("Av. Belgrano 1200", "Tucumán").Value).Value;
        var unit = property.AddUnit("2A", Money.Create(320_000m).Value).Value;
        dbContext.Properties.Add(property);

        var draftLease = Lease.Create(
            org.Id,
            unit.Id,
            tenant.Id,
            now,
            now.AddYears(1),
            unit.MonthlyRent,
            initialStatus: LeaseStatus.Draft).Value;
        dbContext.Leases.Add(draftLease);
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        var tenantHandler = new TerminateLeaseCommandHandler(
            dbContext,
            new FakeCurrentUser(tenant.Id.Value, org.Id.Value, UserRole.Tenant));
        Assert.Equal(
            LeasingErrors.OwnerRoleRequired,
            (await tenantHandler.Handle(new TerminateLeaseCommand(draftLease.Id.Value), CancellationToken.None)).Error);

        var otherOrgHandler = new TerminateLeaseCommandHandler(
            dbContext,
            new FakeCurrentUser(Guid.NewGuid(), Guid.NewGuid(), UserRole.Owner));
        Assert.Equal(
            LeasingErrors.NotFound,
            (await otherOrgHandler.Handle(new TerminateLeaseCommand(draftLease.Id.Value), CancellationToken.None)).Error);
    }
}
