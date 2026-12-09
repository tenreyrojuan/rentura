using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Tenants.Common;
using Rentura.Application.Features.Tenants.SuspendTenant;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;

namespace Rentura.Application.UnitTests.Tenants;

public sealed class SuspendTenantCommandHandlerTests
{
    [Fact]
    public async Task Handle_WhenTenantExistsInOrganization_ShouldSuspendMembershipAndKeepLease()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        await using var dbContext = TestDbContextFactory.Create(new FakeTimeProvider(now));

        var org = Organization.Create("Rentura Demo", Slug.Create("rentura-demo").Value).Value;
        dbContext.Organizations.Add(org);

        var tenant = User.Create(
            Email.Create("sam@rentura.local").Value,
            PersonName.Create("Sam Inquilino").Value).Value;
        tenant.AddMembership(org.Id, UserRole.Tenant, MembershipStatus.Active);
        dbContext.Users.Add(tenant);

        var property = Property.Create(
            org.Id,
            "Edificio Demo",
            Address.Create("Calle 1", "Tucumán").Value).Value;
        var unit = property.AddUnit("2A", Money.Create(300_000m).Value).Value;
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

        var handler = new SuspendTenantCommandHandler(
            dbContext,
            new FakeCurrentUser(Guid.NewGuid(), org.Id, UserRole.Owner));

        var result = await handler.Handle(new SuspendTenantCommand(tenant.Id), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(MembershipStatus.Suspended, result.Value.Status);
        Assert.Equal(1, result.Value.ActiveLeaseCount);

        dbContext.ChangeTracker.Clear();
        var reloadedMembership = await dbContext.Memberships.SingleAsync(m =>
            m.OrganizationId == org.Id && m.UserId == tenant.Id);
        Assert.Equal(MembershipStatus.Suspended, reloadedMembership.Status);
        Assert.Equal(1, await dbContext.Leases.CountAsync(l => l.TenantId == tenant.Id));
    }

    [Fact]
    public async Task Handle_WhenTenantDoesNotExistInCurrentOrganization_ShouldReturnNotFound()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var orgA = Organization.Create("Org A", Slug.Create("org-a").Value).Value;
        var orgB = Organization.Create("Org B", Slug.Create("org-b").Value).Value;
        dbContext.Organizations.AddRange(orgA, orgB);

        var tenantB = User.Create(
            Email.Create("b@rentura.local").Value,
            PersonName.Create("Inquilino B").Value).Value;
        tenantB.AddMembership(orgB.Id, UserRole.Tenant, MembershipStatus.Active);
        dbContext.Users.Add(tenantB);
        await dbContext.SaveChangesAsync();

        var handler = new SuspendTenantCommandHandler(
            dbContext,
            new FakeCurrentUser(Guid.NewGuid(), orgA.Id, UserRole.Owner));

        var result = await handler.Handle(new SuspendTenantCommand(tenantB.Id), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(TenantErrors.TenantNotFound, result.Error);
    }
}
