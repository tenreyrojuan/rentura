using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Tenants.Common;
using Rentura.Application.Features.Tenants.UpdateTenant;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;

namespace Rentura.Application.UnitTests.Tenants;

public sealed class UpdateTenantCommandHandlerTests
{
    [Fact]
    public async Task Handle_WithValidNameAndStatus_ShouldUpdateTenantAndReturnView()
    {
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        await using var dbContext = TestDbContextFactory.Create(new FakeTimeProvider(now));

        var org = Organization.Create("Rentura Demo", Slug.Create("rentura-demo").Value).Value;
        dbContext.Organizations.Add(org);

        var tenant = User.Create(
            Email.Create("sam@rentura.local").Value,
            PersonName.Create("Sam Viejo").Value).Value;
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

        var handler = new UpdateTenantCommandHandler(
            dbContext,
            new FakeCurrentUser(Guid.NewGuid(), org.Id, UserRole.Owner));

        var result = await handler.Handle(
            new UpdateTenantCommand(tenant.Id, "  Sam Renovado  ", "SUSPENDED"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(tenant.Id.Value, result.Value.Id);
        Assert.Equal("Sam Renovado", result.Value.Name);
        Assert.Equal("sam@rentura.local", result.Value.Email);
        Assert.Equal(MembershipStatus.Suspended, result.Value.Status);
        Assert.Equal(1, result.Value.ActiveLeaseCount);

        dbContext.ChangeTracker.Clear();
        var persisted = await dbContext.Users
            .Include(candidate => candidate.Memberships)
            .SingleAsync(candidate => candidate.Id == tenant.Id);
        Assert.Equal("Sam Renovado", persisted.Name.Value);
        Assert.Equal(MembershipStatus.Suspended, persisted.Memberships.Single().Status);
    }

    [Fact]
    public async Task Handle_WithNoFields_ShouldReturnNoFieldsToUpdate()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var handler = new UpdateTenantCommandHandler(
            dbContext,
            new FakeCurrentUser(Guid.NewGuid(), Guid.NewGuid(), UserRole.Owner));

        var result = await handler.Handle(
            new UpdateTenantCommand(Guid.NewGuid(), null, null),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(TenantErrors.NoFieldsToUpdate, result.Error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("A")]
    public async Task Handle_WithInvalidName_ShouldReturnPersonNameInvalid(string invalidName)
    {
        await using var dbContext = TestDbContextFactory.Create();
        var handler = new UpdateTenantCommandHandler(
            dbContext,
            new FakeCurrentUser(Guid.NewGuid(), Guid.NewGuid(), UserRole.Owner));

        var result = await handler.Handle(
            new UpdateTenantCommand(Guid.NewGuid(), invalidName, null),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(CommonErrors.PersonNameInvalid, result.Error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("INVITED")]
    [InlineData("active")]
    [InlineData("DELETED")]
    public async Task Handle_WithInvalidStatus_ShouldReturnInvalidMembershipStatus(string invalidStatus)
    {
        await using var dbContext = TestDbContextFactory.Create();
        var handler = new UpdateTenantCommandHandler(
            dbContext,
            new FakeCurrentUser(Guid.NewGuid(), Guid.NewGuid(), UserRole.Owner));

        var result = await handler.Handle(
            new UpdateTenantCommand(Guid.NewGuid(), null, invalidStatus),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.InvalidMembershipStatus, result.Error);
    }

    [Fact]
    public async Task Handle_WhenTenantBelongsToOtherOrgOrIsOwner_ShouldReturnTenantNotFound()
    {
        await using var dbContext = TestDbContextFactory.Create();

        var orgA = Organization.Create("Org A", Slug.Create("org-a").Value).Value;
        var orgB = Organization.Create("Org B", Slug.Create("org-b").Value).Value;
        dbContext.Organizations.AddRange(orgA, orgB);

        var ownerInOrgA = User.Create(
            Email.Create("owner@rentura.local").Value,
            PersonName.Create("Alex Owner").Value).Value;
        ownerInOrgA.AddMembership(orgA.Id, UserRole.Owner, MembershipStatus.Active);

        var tenantInOrgB = User.Create(
            Email.Create("other@rentura.local").Value,
            PersonName.Create("Otro Inquilino").Value).Value;
        tenantInOrgB.AddMembership(orgB.Id, UserRole.Tenant, MembershipStatus.Active);

        dbContext.Users.AddRange(ownerInOrgA, tenantInOrgB);
        await dbContext.SaveChangesAsync();

        var handler = new UpdateTenantCommandHandler(
            dbContext,
            new FakeCurrentUser(ownerInOrgA.Id, orgA.Id, UserRole.Owner));

        var ownerResult = await handler.Handle(
            new UpdateTenantCommand(ownerInOrgA.Id, "Nuevo Nombre", null),
            CancellationToken.None);
        Assert.Equal(TenantErrors.TenantNotFound, ownerResult.Error);

        var crossOrgResult = await handler.Handle(
            new UpdateTenantCommand(tenantInOrgB.Id, null, "SUSPENDED"),
            CancellationToken.None);
        Assert.Equal(TenantErrors.TenantNotFound, crossOrgResult.Error);
    }
}
