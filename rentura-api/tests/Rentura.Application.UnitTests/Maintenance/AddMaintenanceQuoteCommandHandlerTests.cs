using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Maintenance.AddQuote;
using Rentura.Application.Features.Maintenance.Common;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Identity;
using Rentura.Domain.Maintenance;

namespace Rentura.Application.UnitTests.Maintenance;

public sealed class AddMaintenanceQuoteCommandHandlerTests
{
    [Fact]
    public async Task Handle_AsOwnerOnOpenTicket_ShouldPersistQuoteAndTransitionTicketToWaitingQuote()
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
        dbContext.MaintenanceTickets.Add(ticket);
        await MaintenanceTestData.SaveAndClearAsync(dbContext);

        timeProvider.Advance(TimeSpan.FromHours(1));

        var handler = new AddMaintenanceQuoteCommandHandler(
            dbContext,
            new FakeCurrentUser(owner.Id, org.Id, UserRole.Owner));

        var result = await handler.Handle(
            new AddMaintenanceQuoteCommand(ticket.Id, "  Gasista Pérez  ", 45_000m, "  Cambio de diafragma  "),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(ticket.Id.Value, result.Value.TicketId);
        Assert.Equal("Gasista Pérez", result.Value.Vendor);
        Assert.Equal(45_000m, result.Value.Amount);
        Assert.Equal("Cambio de diafragma", result.Value.Notes);
        Assert.Equal(QuoteStatus.Pending, result.Value.Status);
        Assert.Equal(now.AddHours(1), result.Value.CreatedAt);
        Assert.Null(result.Value.ApprovedAt);

        dbContext.ChangeTracker.Clear();
        var reloadedTicket = await dbContext.MaintenanceTickets
            .Include(t => t.Quotes)
            .SingleAsync(t => t.Id == ticket.Id);
        Assert.Equal(TicketStatus.WaitingQuote, reloadedTicket.Status);
        Assert.Equal(now.AddHours(1), reloadedTicket.UpdatedAt);
        var savedQuote = Assert.Single(reloadedTicket.Quotes);
        Assert.Equal(result.Value.Id, savedQuote.Id.Value);

        var secondResult = await handler.Handle(
            new AddMaintenanceQuoteCommand(ticket.Id, "Gasista López", 42_500.50m, null),
            CancellationToken.None);

        Assert.True(secondResult.IsSuccess);
        Assert.Equal(42_500.50m, secondResult.Value.Amount);

        dbContext.ChangeTracker.Clear();
        var reloadedWithTwoQuotes = await dbContext.MaintenanceTickets
            .Include(t => t.Quotes)
            .SingleAsync(t => t.Id == ticket.Id);
        Assert.Equal(2, reloadedWithTwoQuotes.Quotes.Count);
        Assert.Equal(TicketStatus.WaitingQuote, reloadedWithTwoQuotes.Status);
    }

    [Fact]
    public async Task Handle_WhenTicketClosedOrMissingOrOtherOrg_ShouldReturnExpectedError()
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

        var closedTicket = MaintenanceTicket.Create(org1.Id, unit1.Id, owner1.Id, "Cerrado", "Ya resuelto").Value;
        closedTicket.ChangeStatus(TicketStatus.InProgress);
        closedTicket.ChangeStatus(TicketStatus.Resolved);

        var otherOrgTicket = MaintenanceTicket.Create(org2.Id, unit2.Id, owner2.Id, "Ajeno", "Otra org").Value;
        dbContext.MaintenanceTickets.AddRange(closedTicket, otherOrgTicket);

        await MaintenanceTestData.SaveAndClearAsync(dbContext);

        var handler = new AddMaintenanceQuoteCommandHandler(
            dbContext,
            new FakeCurrentUser(owner1.Id, org1.Id, UserRole.Owner));

        var closedResult = await handler.Handle(
            new AddMaintenanceQuoteCommand(closedTicket.Id, "Proveedor", 10_000m, null),
            CancellationToken.None);
        Assert.Equal(MaintenanceTicketErrors.TicketClosed, closedResult.Error);

        var crossOrgResult = await handler.Handle(
            new AddMaintenanceQuoteCommand(otherOrgTicket.Id, "Proveedor", 10_000m, null),
            CancellationToken.None);
        Assert.Equal(MaintenanceErrors.TicketNotFoundOrClosed, crossOrgResult.Error);

        var missingResult = await handler.Handle(
            new AddMaintenanceQuoteCommand(Guid.NewGuid(), "Proveedor", 10_000m, null),
            CancellationToken.None);
        Assert.Equal(MaintenanceErrors.TicketNotFoundOrClosed, missingResult.Error);
    }

    [Fact]
    public async Task Handle_AsTenantOrInvalidQuoteInput_ShouldReturnForbiddenOrValidation()
    {
        await using var dbContext = TestDbContextFactory.Create();

        var tenantHandler = new AddMaintenanceQuoteCommandHandler(
            dbContext,
            new FakeCurrentUser(Guid.NewGuid(), Guid.NewGuid(), UserRole.Tenant));

        var forbidden = await tenantHandler.Handle(
            new AddMaintenanceQuoteCommand(Guid.NewGuid(), "Proveedor", 100m, null),
            CancellationToken.None);
        Assert.Equal(MaintenanceErrors.OwnerRequiredForQuotes, forbidden.Error);

        var ownerHandler = new AddMaintenanceQuoteCommandHandler(
            dbContext,
            new FakeCurrentUser(Guid.NewGuid(), Guid.NewGuid(), UserRole.Owner));

        var noVendor = await ownerHandler.Handle(
            new AddMaintenanceQuoteCommand(Guid.NewGuid(), "  ", 100m, null),
            CancellationToken.None);
        Assert.Equal(MaintenanceTicketErrors.InvalidQuoteInput, noVendor.Error);

        var zeroAmount = await ownerHandler.Handle(
            new AddMaintenanceQuoteCommand(Guid.NewGuid(), "Proveedor", 0m, null),
            CancellationToken.None);
        Assert.Equal(MaintenanceTicketErrors.InvalidQuoteInput, zeroAmount.Error);

        var longNotes = await ownerHandler.Handle(
            new AddMaintenanceQuoteCommand(Guid.NewGuid(), "Proveedor", 100m, new string('x', 1001)),
            CancellationToken.None);
        Assert.Equal(MaintenanceTicketErrors.QuoteNotesTooLong, longNotes.Error);
    }
}
