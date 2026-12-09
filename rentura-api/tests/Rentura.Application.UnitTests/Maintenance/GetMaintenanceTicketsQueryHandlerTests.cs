using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Maintenance.Common;
using Rentura.Application.Features.Maintenance.GetTickets;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Maintenance;

namespace Rentura.Application.UnitTests.Maintenance;

public sealed class GetMaintenanceTicketsQueryHandlerTests
{
    [Fact]
    public async Task Handle_AsOwner_ShouldReturnAllOrgTicketsOrderedByPriorityAndUpdatedAtAndAllOrgUnits()
    {
        var now = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var org1 = MaintenanceTestData.CreateOrganization("Org Uno", "org-uno");
        var org2 = MaintenanceTestData.CreateOrganization("Org Dos", "org-dos");
        dbContext.Organizations.AddRange(org1, org2);

        var owner1 = MaintenanceTestData.CreateMemberUser(org1.Id, "owner1@rentura.local", "Owner Uno", UserRole.Owner);
        var tenant1 = MaintenanceTestData.CreateMemberUser(org1.Id, "tenant1@rentura.local", "Tenant Uno", UserRole.Tenant);
        var owner2 = MaintenanceTestData.CreateMemberUser(org2.Id, "owner2@rentura.local", "Owner Dos", UserRole.Owner);
        dbContext.Users.AddRange(owner1, tenant1, owner2);

        var propB = MaintenanceTestData.CreatePropertyWithUnit(org1.Id, "Edificio B", "1B").Property;
        var unitB2 = propB.AddUnit("1A", Money.Create(250_000m).Value).Value;
        var (propA, unitA1) = MaintenanceTestData.CreatePropertyWithUnit(org1.Id, "Edificio A", "2A");
        var (propOther, unitOther) = MaintenanceTestData.CreatePropertyWithUnit(org2.Id, "Edificio Z", "9Z");
        dbContext.Properties.AddRange(propB, propA, propOther);

        var lowTicket = MaintenanceTicket.Create(
            org1.Id, unitA1.Id, tenant1.Id, "Luz pasillo", "Titila lámpara", MaintenanceCategory.Electrical, TicketPriority.Low).Value;
        var normalOlder = MaintenanceTicket.Create(
            org1.Id, unitB2.Id, owner1.Id, "Canilla", "Gotea", MaintenanceCategory.Plumbing, TicketPriority.Normal).Value;
        var otherOrgTicket = MaintenanceTicket.Create(
            org2.Id, unitOther.Id, owner2.Id, "Otro", "Otra org", MaintenanceCategory.Other, TicketPriority.Emergency).Value;

        dbContext.MaintenanceTickets.AddRange(lowTicket, normalOlder, otherOrgTicket);
        await dbContext.SaveChangesAsync();

        timeProvider.Advance(TimeSpan.FromMinutes(10));
        var normalNewer = MaintenanceTicket.Create(
            org1.Id, unitA1.Id, tenant1.Id, "Puerta", "Traba cerradura", MaintenanceCategory.Structure, TicketPriority.Normal).Value;
        var emergencyTicket = MaintenanceTicket.Create(
            org1.Id, unitA1.Id, tenant1.Id, "Olor a gas", "Fuga en cocina", MaintenanceCategory.Gas, TicketPriority.Emergency).Value;
        emergencyTicket.AddQuote("Gasista 1", Money.Create(15_000m).Value, "Primera visita");
        dbContext.MaintenanceTickets.AddRange(normalNewer, emergencyTicket);
        await dbContext.SaveChangesAsync();

        timeProvider.Advance(TimeSpan.FromMinutes(5));
        emergencyTicket.AddQuote("Gasista 2", Money.Create(20_000m).Value, "Segunda visita");
        await MaintenanceTestData.SaveAndClearAsync(dbContext);

        var handler = new GetMaintenanceTicketsQueryHandler(
            dbContext,
            new FakeCurrentUser(owner1.Id, org1.Id, UserRole.Owner));

        var result = await handler.Handle(new GetMaintenanceTicketsQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(4, result.Value.Tickets.Count);
        Assert.Equal(
            [emergencyTicket.Id.Value, normalNewer.Id.Value, normalOlder.Id.Value, lowTicket.Id.Value],
            result.Value.Tickets.Select(t => t.Id).ToArray());

        var returnedEmergency = result.Value.Tickets[0];
        Assert.Equal(2, returnedEmergency.Quotes.Count);
        Assert.Equal("Gasista 2", returnedEmergency.Quotes[0].Vendor);
        Assert.Equal("Gasista 1", returnedEmergency.Quotes[1].Vendor);
        Assert.Equal("Edificio A", returnedEmergency.Unit.PropertyName);
        Assert.Equal("2A", returnedEmergency.Unit.Number);

        Assert.Equal(3, result.Value.RequestableUnits.Count);
        Assert.Equal(
            [
                ("Edificio A", "2A"),
                ("Edificio B", "1A"),
                ("Edificio B", "1B"),
            ],
            result.Value.RequestableUnits.Select(u => (u.PropertyName, u.Number)).ToArray());
    }

    [Fact]
    public async Task Handle_AsTenant_ShouldReturnOnlyOwnOrgTicketsAndUnitsWithActiveLease()
    {
        var now = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var org1 = MaintenanceTestData.CreateOrganization("Org Uno", "org-uno");
        var org2 = MaintenanceTestData.CreateOrganization("Org Dos", "org-dos");
        dbContext.Organizations.AddRange(org1, org2);

        var tenantA = MaintenanceTestData.CreateMemberUser(org1.Id, "tenanta@rentura.local", "Tenant A", UserRole.Tenant);
        var tenantB = MaintenanceTestData.CreateMemberUser(org1.Id, "tenantb@rentura.local", "Tenant B", UserRole.Tenant);
        dbContext.Users.AddRange(tenantA, tenantB);

        var (prop1, unitActive) = MaintenanceTestData.CreatePropertyWithUnit(org1.Id, "Edificio Centro", "1A");
        var unitDraft = prop1.AddUnit("2A", Money.Create(280_000m).Value).Value;
        var unitTerminated = prop1.AddUnit("3A", Money.Create(290_000m).Value).Value;
        var unitOtherTenant = prop1.AddUnit("4A", Money.Create(310_000m).Value).Value;
        var (prop2, unitOtherOrg) = MaintenanceTestData.CreatePropertyWithUnit(org2.Id, "Edificio Norte", "5A");
        dbContext.Properties.AddRange(prop1, prop2);

        var activeLease = MaintenanceTestData.CreateLease(org1.Id, unitActive.Id, tenantA.Id, now, LeaseStatus.Active);
        var draftLease = MaintenanceTestData.CreateLease(org1.Id, unitDraft.Id, tenantA.Id, now, LeaseStatus.Draft);
        var terminatedLease = MaintenanceTestData.CreateLease(org1.Id, unitTerminated.Id, tenantA.Id, now, LeaseStatus.Active);
        terminatedLease.Terminate();
        var otherTenantLease = MaintenanceTestData.CreateLease(org1.Id, unitOtherTenant.Id, tenantB.Id, now, LeaseStatus.Active);
        var otherOrgLease = MaintenanceTestData.CreateLease(org2.Id, unitOtherOrg.Id, tenantA.Id, now, LeaseStatus.Active);
        dbContext.Leases.AddRange(activeLease, draftLease, terminatedLease, otherTenantLease, otherOrgLease);

        var ownTicket1 = MaintenanceTicket.Create(
            org1.Id, unitActive.Id, tenantA.Id, "Mío 1", "Desc 1", MaintenanceCategory.Other, TicketPriority.Normal).Value;
        var ownTicketOldLease = MaintenanceTicket.Create(
            org1.Id, unitTerminated.Id, tenantA.Id, "Mío previo", "Desc previo", MaintenanceCategory.Other, TicketPriority.High).Value;
        var otherTenantTicket = MaintenanceTicket.Create(
            org1.Id, unitOtherTenant.Id, tenantB.Id, "Ajeno", "Desc ajeno", MaintenanceCategory.Other, TicketPriority.Emergency).Value;
        var otherOrgOwnTicket = MaintenanceTicket.Create(
            org2.Id, unitOtherOrg.Id, tenantA.Id, "Otra org", "Desc otra org", MaintenanceCategory.Other, TicketPriority.Emergency).Value;
        dbContext.MaintenanceTickets.AddRange(ownTicket1, ownTicketOldLease, otherTenantTicket, otherOrgOwnTicket);

        await MaintenanceTestData.SaveAndClearAsync(dbContext);

        var handler = new GetMaintenanceTicketsQueryHandler(
            dbContext,
            new FakeCurrentUser(tenantA.Id, org1.Id, UserRole.Tenant));

        var result = await handler.Handle(new GetMaintenanceTicketsQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal([ownTicketOldLease.Id.Value, ownTicket1.Id.Value], result.Value.Tickets.Select(t => t.Id).ToArray());

        var requestable = Assert.Single(result.Value.RequestableUnits);
        Assert.Equal(unitActive.Id.Value, requestable.Id);
        Assert.Equal("1A", requestable.Number);
        Assert.Equal("Edificio Centro", requestable.PropertyName);
    }

    [Fact]
    public async Task Handle_WhenUnauthenticated_ShouldReturnUnauthorized()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var handler = new GetMaintenanceTicketsQueryHandler(dbContext, new FakeCurrentUser());

        var result = await handler.Handle(new GetMaintenanceTicketsQuery(), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(MaintenanceErrors.Unauthorized, result.Error);
    }
}
