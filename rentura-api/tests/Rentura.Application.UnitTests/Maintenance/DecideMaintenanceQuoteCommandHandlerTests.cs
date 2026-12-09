using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Maintenance.Common;
using Rentura.Application.Features.Maintenance.DecideQuote;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Maintenance;

namespace Rentura.Application.UnitTests.Maintenance;

public sealed class DecideMaintenanceQuoteCommandHandlerTests
{
    [Fact]
    public async Task Handle_ApproveAndReject_ShouldUpdateQuoteAndTicketAccordinglyWithoutAutoRejectingSiblings()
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
        var quote1 = ticket.AddQuote("Gasista 1", Money.Create(50_000m).Value).Value;
        var quote2 = ticket.AddQuote("Gasista 2", Money.Create(42_000m).Value).Value;
        var quote3 = ticket.AddQuote("Gasista 3", Money.Create(48_000m).Value).Value;
        dbContext.MaintenanceTickets.Add(ticket);
        await MaintenanceTestData.SaveAndClearAsync(dbContext);

        timeProvider.Advance(TimeSpan.FromMinutes(30));

        var handler = new DecideMaintenanceQuoteCommandHandler(
            dbContext,
            new FakeCurrentUser(owner.Id, org.Id, UserRole.Owner),
            timeProvider);

        var rejectResult = await handler.Handle(
            new DecideMaintenanceQuoteCommand(quote1.Id, "REJECTED"),
            CancellationToken.None);

        Assert.True(rejectResult.IsSuccess);
        Assert.Equal(QuoteStatus.Rejected, rejectResult.Value.Status);
        Assert.Null(rejectResult.Value.ApprovedAt);

        dbContext.ChangeTracker.Clear();
        var afterReject = await dbContext.MaintenanceTickets.SingleAsync(t => t.Id == ticket.Id);
        Assert.Equal(TicketStatus.WaitingQuote, afterReject.Status);

        timeProvider.Advance(TimeSpan.FromMinutes(15));
        var expectedApproveTime = timeProvider.GetUtcNow();

        var approveResult = await handler.Handle(
            new DecideMaintenanceQuoteCommand(quote2.Id, "APPROVED"),
            CancellationToken.None);

        Assert.True(approveResult.IsSuccess);
        Assert.Equal(QuoteStatus.Approved, approveResult.Value.Status);
        Assert.Equal(expectedApproveTime, approveResult.Value.ApprovedAt);

        dbContext.ChangeTracker.Clear();
        var afterApprove = await dbContext.MaintenanceTickets
            .Include(t => t.Quotes)
            .SingleAsync(t => t.Id == ticket.Id);
        Assert.Equal(TicketStatus.Approved, afterApprove.Status);
        Assert.Equal(owner.Id, afterApprove.Quotes.Single(q => q.Id == quote2.Id).ApprovedById);
        Assert.Equal(QuoteStatus.Pending, afterApprove.Quotes.Single(q => q.Id == quote3.Id).Status);

        var alreadyDecidedResult = await handler.Handle(
            new DecideMaintenanceQuoteCommand(quote2.Id, "REJECTED"),
            CancellationToken.None);
        Assert.True(alreadyDecidedResult.IsFailure);
        Assert.Equal(MaintenanceTicketErrors.QuoteAlreadyDecided, alreadyDecidedResult.Error);
    }

    [Fact]
    public async Task Handle_WithOtherOrgOrInvalidDecisionOrTenant_ShouldReturnExpectedErrors()
    {
        var now = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var org1 = MaintenanceTestData.CreateOrganization("Org 1", "org-1");
        var org2 = MaintenanceTestData.CreateOrganization("Org 2", "org-2");
        dbContext.Organizations.AddRange(org1, org2);

        var owner1 = MaintenanceTestData.CreateMemberUser(org1.Id, "owner1@rentura.local", "Owner 1", UserRole.Owner);
        var owner2 = MaintenanceTestData.CreateMemberUser(org2.Id, "owner2@rentura.local", "Owner 2", UserRole.Owner);
        dbContext.Users.AddRange(owner1, owner2);

        var (prop2, unit2) = MaintenanceTestData.CreatePropertyWithUnit(org2.Id, "Edificio 2", "2A");
        dbContext.Properties.Add(prop2);

        var ticket2 = MaintenanceTicket.Create(org2.Id, unit2.Id, owner2.Id, "Ajeno", "Otra org").Value;
        var quote2 = ticket2.AddQuote("Proveedor", Money.Create(10_000m).Value).Value;
        dbContext.MaintenanceTickets.Add(ticket2);
        await MaintenanceTestData.SaveAndClearAsync(dbContext);

        var tenantHandler = new DecideMaintenanceQuoteCommandHandler(
            dbContext,
            new FakeCurrentUser(owner1.Id, org1.Id, UserRole.Tenant),
            timeProvider);
        Assert.Equal(
            MaintenanceErrors.OwnerRequiredForQuoteDecision,
            (await tenantHandler.Handle(new DecideMaintenanceQuoteCommand(quote2.Id, "APPROVED"), CancellationToken.None)).Error);

        var ownerHandler = new DecideMaintenanceQuoteCommandHandler(
            dbContext,
            new FakeCurrentUser(owner1.Id, org1.Id, UserRole.Owner),
            timeProvider);

        foreach (var badDecision in new[] { null, "", "PENDING", "Approved", "OTHER" })
        {
            Assert.Equal(
                MaintenanceErrors.InvalidQuoteDecision,
                (await ownerHandler.Handle(new DecideMaintenanceQuoteCommand(quote2.Id, badDecision), CancellationToken.None)).Error);
        }

        Assert.Equal(
            MaintenanceTicketErrors.QuoteNotFound,
            (await ownerHandler.Handle(new DecideMaintenanceQuoteCommand(quote2.Id, "APPROVED"), CancellationToken.None)).Error);
    }
}
