using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Maintenance.Common;
using Rentura.Application.Features.Maintenance.UpdateTicketStatus;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Maintenance;

namespace Rentura.Application.UnitTests.Maintenance;

public sealed class UpdateMaintenanceTicketStatusCommandHandlerTests
{
    [Fact]
    public async Task Handle_ValidTransitions_ShouldUpdateStatusAndReturnTicketViewWithSortedQuotes()
    {
        var now = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var org = MaintenanceTestData.CreateOrganization();
        dbContext.Organizations.Add(org);

        var owner = MaintenanceTestData.CreateMemberUser(org.Id, "owner@rentura.local", "Alex", UserRole.Owner);
        dbContext.Users.Add(owner);

        var (property, unit) = MaintenanceTestData.CreatePropertyWithUnit(org.Id, "Edificio Demo", "2A");
        dbContext.Properties.Add(property);

        var ticket = MaintenanceTicket.Create(org.Id, unit.Id, owner.Id, "Calefón", "Sin agua caliente").Value;
        ticket.AddQuote("Gasista 1", Money.Create(30_000m).Value);
        dbContext.MaintenanceTickets.Add(ticket);
        await dbContext.SaveChangesAsync();

        timeProvider.Advance(TimeSpan.FromMinutes(10));
        ticket.AddQuote("Gasista 2", Money.Create(35_000m).Value);
        await MaintenanceTestData.SaveAndClearAsync(dbContext);

        var handler = new UpdateMaintenanceTicketStatusCommandHandler(
            dbContext,
            new FakeCurrentUser(owner.Id, org.Id, UserRole.Owner));

        var toInProgress = await handler.Handle(
            new UpdateMaintenanceTicketStatusCommand(ticket.Id, "IN_PROGRESS"),
            CancellationToken.None);

        Assert.True(toInProgress.IsSuccess);
        Assert.Equal(TicketStatus.InProgress, toInProgress.Value.Status);
        Assert.Equal("Edificio Demo", toInProgress.Value.Unit.PropertyName);
        Assert.Equal("2A", toInProgress.Value.Unit.Number);
        Assert.Equal(2, toInProgress.Value.Quotes.Count);
        Assert.Equal("Gasista 2", toInProgress.Value.Quotes[0].Vendor);

        var toResolved = await handler.Handle(
            new UpdateMaintenanceTicketStatusCommand(ticket.Id, "RESOLVED"),
            CancellationToken.None);

        Assert.True(toResolved.IsSuccess);
        Assert.Equal(TicketStatus.Resolved, toResolved.Value.Status);

        var stored = await dbContext.MaintenanceTickets.AsNoTracking().SingleAsync(t => t.Id == ticket.Id);
        Assert.Equal(TicketStatus.Resolved, stored.Status);
    }

    [Fact]
    public async Task Handle_InvalidStatusesTransitionsAndIsolation_ShouldReturnExpectedErrors()
    {
        var now = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        await using var dbContext = TestDbContextFactory.Create(new FakeTimeProvider(now));

        var org1 = MaintenanceTestData.CreateOrganization("Org 1", "org-1");
        var org2 = MaintenanceTestData.CreateOrganization("Org 2", "org-2");
        dbContext.Organizations.AddRange(org1, org2);

        var owner1 = MaintenanceTestData.CreateMemberUser(org1.Id, "owner1@rentura.local", "Owner 1", UserRole.Owner);
        var owner2 = MaintenanceTestData.CreateMemberUser(org2.Id, "owner2@rentura.local", "Owner 2", UserRole.Owner);
        dbContext.Users.AddRange(owner1, owner2);

        var (prop1, unit1) = MaintenanceTestData.CreatePropertyWithUnit(org1.Id, "Edificio 1", "1A");
        var (prop2, unit2) = MaintenanceTestData.CreatePropertyWithUnit(org2.Id, "Edificio 2", "2A");
        dbContext.Properties.AddRange(prop1, prop2);

        var openTicket = MaintenanceTicket.Create(org1.Id, unit1.Id, owner1.Id, "Abierto", "Detalle").Value;
        var otherOrgTicket = MaintenanceTicket.Create(org2.Id, unit2.Id, owner2.Id, "Ajeno", "Otra org").Value;
        dbContext.MaintenanceTickets.AddRange(openTicket, otherOrgTicket);
        await MaintenanceTestData.SaveAndClearAsync(dbContext);

        var tenantHandler = new UpdateMaintenanceTicketStatusCommandHandler(
            dbContext,
            new FakeCurrentUser(owner1.Id, org1.Id, UserRole.Tenant));
        Assert.Equal(
            MaintenanceErrors.OwnerRequiredForStatusChange,
            (await tenantHandler.Handle(new UpdateMaintenanceTicketStatusCommand(openTicket.Id, "IN_PROGRESS"), CancellationToken.None)).Error);

        var ownerHandler = new UpdateMaintenanceTicketStatusCommandHandler(
            dbContext,
            new FakeCurrentUser(owner1.Id, org1.Id, UserRole.Owner));

        foreach (var badStatus in new[] { null, "", "OPEN", "APPROVED", "InProgress", "INVALID" })
        {
            Assert.Equal(
                MaintenanceTicketErrors.StatusNotAllowed,
                (await ownerHandler.Handle(new UpdateMaintenanceTicketStatusCommand(openTicket.Id, badStatus), CancellationToken.None)).Error);
        }

        Assert.Equal(
            MaintenanceTicketErrors.TransitionNotAllowed,
            (await ownerHandler.Handle(new UpdateMaintenanceTicketStatusCommand(openTicket.Id, "RESOLVED"), CancellationToken.None)).Error);

        Assert.Equal(
            MaintenanceErrors.TicketNotFound,
            (await ownerHandler.Handle(new UpdateMaintenanceTicketStatusCommand(otherOrgTicket.Id, "IN_PROGRESS"), CancellationToken.None)).Error);

        Assert.Equal(
            MaintenanceErrors.TicketNotFound,
            (await ownerHandler.Handle(new UpdateMaintenanceTicketStatusCommand(Guid.NewGuid(), "IN_PROGRESS"), CancellationToken.None)).Error);
    }
}
