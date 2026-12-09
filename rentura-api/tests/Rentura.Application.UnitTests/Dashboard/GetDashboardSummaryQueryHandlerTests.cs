using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Dashboard.GetSummary;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Maintenance;
using Rentura.Domain.Organizations;
using Rentura.Domain.Payments;
using Rentura.Domain.Properties;
using Rentura.SharedKernel;

namespace Rentura.Application.UnitTests.Dashboard;

public sealed class GetDashboardSummaryQueryHandlerTests
{
    [Fact]
    public async Task Handle_WithActivePortfolioTicketsAndPayments_ShouldComputeSummaryAndIsolateOrganization()
    {
        var baseNow = new DateTimeOffset(2026, 12, 15, 14, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(baseNow);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var targetOrg = Organization.Create("Rentura Demo", Slug.Create("rentura-demo").Value).Value;
        var otherOrg = Organization.Create("Otra Org", Slug.Create("otra-org").Value).Value;
        dbContext.Organizations.AddRange(targetOrg, otherOrg);

        var ownerId = UserId.New();
        var tenantId = UserId.New();

        var olderProperty = Property.Create(
            targetOrg.Id,
            "Edificio Norte",
            Address.Create("San Martín 100", "Salta").Value).Value;
        var unit1A = olderProperty.AddUnit("1A", Money.Create(200000m, Currency.Ars).Value).Value;
        olderProperty.MarkUnitOccupied(unit1A.Id);
        olderProperty.AddUnit("1B", Money.Create(210000m, Currency.Ars).Value);
        var unit1C = olderProperty.AddUnit("1C", Money.Create(220000m, Currency.Ars).Value).Value;
        olderProperty.UpdateUnit(unit1C.Id, null, null, UnitStatus.Maintenance, false, false);
        var unit1D = olderProperty.AddUnit("1D", Money.Create(230000m, Currency.Ars).Value).Value;
        olderProperty.ArchiveUnit(unit1D.Id, false, false);

        dbContext.Properties.Add(olderProperty);
        await dbContext.SaveChangesAsync();

        timeProvider.Advance(TimeSpan.FromMinutes(10));

        var newerProperty = Property.Create(
            targetOrg.Id,
            "Torre Sur",
            Address.Create("Av. Belgrano 1200", "San Miguel de Tucumán").Value).Value;
        var unit2A = newerProperty.AddUnit("2A", Money.Create(320000m, Currency.Ars).Value).Value;
        newerProperty.MarkUnitOccupied(unit2A.Id);
        for (var i = 2; i <= 8; i++)
        {
            newerProperty.AddUnit($"2{(char)('A' + i - 1)}", Money.Create(300000m, Currency.Ars).Value);
        }

        var archivedProperty = Property.Create(
            targetOrg.Id,
            "Propiedad Archivada",
            Address.Create("Calle Falsa 999", "Córdoba").Value).Value;
        var archivedPropUnit = archivedProperty.AddUnit("9A", Money.Create(150000m, Currency.Ars).Value).Value;
        archivedProperty.MarkUnitOccupied(archivedPropUnit.Id);
        archivedProperty.Archive(hasActiveLeases: false);

        var otherOrgProperty = Property.Create(
            otherOrg.Id,
            "Edificio Ajeno",
            Address.Create("Av. Rivadavia 500", "Buenos Aires").Value).Value;
        var otherUnit = otherOrgProperty.AddUnit("5A", Money.Create(500000m, Currency.Ars).Value).Value;
        otherOrgProperty.MarkUnitOccupied(otherUnit.Id);

        dbContext.Properties.AddRange(newerProperty, archivedProperty, otherOrgProperty);

        var openTicket = MaintenanceTicket.Create(
            targetOrg.Id,
            unit2A.Id,
            tenantId,
            "Ticket abierto",
            "Descripción abierta",
            MaintenanceCategory.Plumbing,
            TicketPriority.Normal).Value;

        var inProgressTicket = MaintenanceTicket.Create(
            targetOrg.Id,
            unit2A.Id,
            tenantId,
            "Ticket en curso",
            "Descripción en curso",
            MaintenanceCategory.Electrical,
            TicketPriority.High).Value;
        inProgressTicket.ChangeStatus(TicketStatus.InProgress);

        var waitingQuoteTicket = MaintenanceTicket.Create(
            targetOrg.Id,
            unit2A.Id,
            tenantId,
            "Ticket esperando presupuesto",
            "Descripción presupuesto",
            MaintenanceCategory.Gas,
            TicketPriority.Normal).Value;
        waitingQuoteTicket.ChangeStatus(TicketStatus.WaitingQuote);

        var approvedTicket = MaintenanceTicket.Create(
            targetOrg.Id,
            unit2A.Id,
            tenantId,
            "Ticket aprobado",
            "Descripción aprobado",
            MaintenanceCategory.Gas,
            TicketPriority.Normal).Value;
        var approvedQuote = approvedTicket.AddQuote("Gasista Pérez", Money.Create(15000m, Currency.Ars).Value).Value;
        approvedTicket.DecideQuote(approvedQuote.Id, approved: true, ownerId, timeProvider.GetUtcNow());

        var resolvedTicket = MaintenanceTicket.Create(
            targetOrg.Id,
            unit2A.Id,
            tenantId,
            "Ticket resuelto",
            "Descripción resuelto",
            MaintenanceCategory.Other,
            TicketPriority.Low).Value;
        resolvedTicket.ChangeStatus(TicketStatus.InProgress);
        resolvedTicket.ChangeStatus(TicketStatus.Resolved);

        var cancelledTicket = MaintenanceTicket.Create(
            targetOrg.Id,
            unit2A.Id,
            tenantId,
            "Ticket cancelado",
            "Descripción cancelado",
            MaintenanceCategory.Other,
            TicketPriority.Low).Value;
        cancelledTicket.ChangeStatus(TicketStatus.Cancelled);

        var otherOrgTicket = MaintenanceTicket.Create(
            otherOrg.Id,
            otherUnit.Id,
            UserId.New(),
            "Ticket ajeno",
            "Descripción ajena",
            MaintenanceCategory.Other,
            TicketPriority.Emergency).Value;

        dbContext.MaintenanceTickets.AddRange(
            openTicket,
            inProgressTicket,
            waitingQuoteTicket,
            approvedTicket,
            resolvedTicket,
            cancelledTicket,
            otherOrgTicket);

        var lease = Lease.Create(
            targetOrg.Id,
            unit2A.Id,
            tenantId,
            baseNow.AddMonths(-8),
            baseNow.AddMonths(4),
            Money.Create(320000m, Currency.Ars).Value,
            initialStatus: LeaseStatus.Active).Value;
        var otherLease = Lease.Create(
            otherOrg.Id,
            otherUnit.Id,
            UserId.New(),
            baseNow.AddMonths(-2),
            baseNow.AddMonths(10),
            Money.Create(500000m, Currency.Ars).Value,
            initialStatus: LeaseStatus.Active).Value;
        dbContext.Leases.AddRange(lease, otherLease);

        var pendingPayment1 = CreatePayment(targetOrg.Id, lease.Id, ownerId, "2026-12", 320000m, baseNow);
        var pendingPayment2 = CreatePayment(
            targetOrg.Id,
            lease.Id,
            ownerId,
            "2026-12-EXP",
            18000m,
            baseNow,
            PaymentCategory.Utility,
            "EDET");
        var cancelledPayment = CreatePayment(
            targetOrg.Id,
            lease.Id,
            ownerId,
            "2026-12-CAN",
            12000m,
            baseNow,
            PaymentCategory.Other);
        cancelledPayment.Cancel();

        var paidCurrent1 = CreatePayment(targetOrg.Id, lease.Id, ownerId, "2026-12-PAID", 320000m, baseNow, PaymentCategory.Other);
        paidCurrent1.MarkAsPaid(new DateTimeOffset(2026, 12, 5, 15, 0, 0, TimeSpan.Zero), "REC-1", ownerId);

        var paidCurrent2 = CreatePayment(targetOrg.Id, lease.Id, ownerId, "2026-12-PAID2", 45000.50m, baseNow, PaymentCategory.Other);
        paidCurrent2.MarkAsPaid(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero), "REC-2", ownerId);

        var paidThreeMonthsAgo = CreatePayment(targetOrg.Id, lease.Id, ownerId, "2026-09", 300000m, baseNow);
        paidThreeMonthsAgo.MarkAsPaid(new DateTimeOffset(2026, 9, 10, 12, 0, 0, TimeSpan.Zero), "REC-3", ownerId);

        var paidFiveMonthsAgo = CreatePayment(targetOrg.Id, lease.Id, ownerId, "2026-07", 280000m, baseNow);
        paidFiveMonthsAgo.MarkAsPaid(new DateTimeOffset(2026, 7, 1, 0, 0, 0, TimeSpan.Zero), "REC-4", ownerId);

        var paidSixMonthsAgo = CreatePayment(targetOrg.Id, lease.Id, ownerId, "2026-06", 250000m, baseNow);
        paidSixMonthsAgo.MarkAsPaid(new DateTimeOffset(2026, 6, 30, 23, 59, 59, TimeSpan.Zero), "REC-5", ownerId);

        var otherOrgPendingPayment = CreatePayment(otherOrg.Id, otherLease.Id, UserId.New(), "2026-12", 500000m, baseNow);
        var otherOrgPaidPayment = CreatePayment(
            otherOrg.Id,
            otherLease.Id,
            UserId.New(),
            "2026-12-OTHER",
            900000m,
            baseNow,
            PaymentCategory.Other);
        otherOrgPaidPayment.MarkAsPaid(new DateTimeOffset(2026, 12, 3, 12, 0, 0, TimeSpan.Zero));

        dbContext.RentalPayments.AddRange(
            pendingPayment1,
            pendingPayment2,
            cancelledPayment,
            paidCurrent1,
            paidCurrent2,
            paidThreeMonthsAgo,
            paidFiveMonthsAgo,
            paidSixMonthsAgo,
            otherOrgPendingPayment,
            otherOrgPaidPayment);

        await dbContext.SaveChangesAsync();

        var currentUser = new FakeCurrentUser(ownerId.Value, targetOrg.Id.Value, UserRole.Owner);
        var handler = new GetDashboardSummaryQueryHandler(dbContext, currentUser, timeProvider);

        var result = await handler.Handle(new GetDashboardSummaryQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var summary = result.Value;

        Assert.Equal(365000.50m, summary.Stats.MonthlyIncome);
        Assert.Equal(18, summary.Stats.Occupancy);
        Assert.Equal(2, summary.Stats.PendingPayments);
        Assert.Equal(3, summary.Stats.OpenTickets);

        Assert.Equal(11, summary.Portfolio.TotalUnits);
        Assert.Equal(2, summary.Portfolio.OccupiedUnits);
        Assert.Equal(8, summary.Portfolio.AvailableUnits);
        Assert.Equal(1, summary.Portfolio.MaintenanceUnits);

        Assert.Equal(2, summary.Properties.Count);
        Assert.Equal(newerProperty.Id.Value, summary.Properties[0].Id);
        Assert.Equal("Torre Sur", summary.Properties[0].Name);
        Assert.Equal("Av. Belgrano 1200, San Miguel de Tucumán", summary.Properties[0].Address);
        Assert.Equal(8, summary.Properties[0].Units);
        Assert.Equal(13, summary.Properties[0].Occupancy);

        Assert.Equal(olderProperty.Id.Value, summary.Properties[1].Id);
        Assert.Equal("Edificio Norte", summary.Properties[1].Name);
        Assert.Equal("San Martín 100, Salta", summary.Properties[1].Address);
        Assert.Equal(3, summary.Properties[1].Units);
        Assert.Equal(33, summary.Properties[1].Occupancy);

        Assert.Empty(summary.RecentActivity);

        Assert.Equal(6, summary.IncomeHistory.Count);
        Assert.Equal(new DashboardIncomeHistoryItemResponse("2026-07", 280000m), summary.IncomeHistory[0]);
        Assert.Equal(new DashboardIncomeHistoryItemResponse("2026-08", 0m), summary.IncomeHistory[1]);
        Assert.Equal(new DashboardIncomeHistoryItemResponse("2026-09", 300000m), summary.IncomeHistory[2]);
        Assert.Equal(new DashboardIncomeHistoryItemResponse("2026-10", 0m), summary.IncomeHistory[3]);
        Assert.Equal(new DashboardIncomeHistoryItemResponse("2026-11", 0m), summary.IncomeHistory[4]);
        Assert.Equal(new DashboardIncomeHistoryItemResponse("2026-12", 365000.50m), summary.IncomeHistory[5]);
    }

    [Fact]
    public async Task Handle_WithEmptyOrganization_ShouldReturnZerosAndSixZeroHistoryMonths()
    {
        var now = new DateTimeOffset(2026, 2, 10, 12, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var organization = Organization.Create("Vacía", Slug.Create("vacia").Value).Value;
        dbContext.Organizations.Add(organization);
        await dbContext.SaveChangesAsync();

        var currentUser = new FakeCurrentUser(Guid.NewGuid(), organization.Id.Value, UserRole.Owner);
        var handler = new GetDashboardSummaryQueryHandler(dbContext, currentUser, timeProvider);

        var result = await handler.Handle(new GetDashboardSummaryQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(0m, result.Value.Stats.MonthlyIncome);
        Assert.Equal(0, result.Value.Stats.Occupancy);
        Assert.Equal(0, result.Value.Stats.PendingPayments);
        Assert.Equal(0, result.Value.Stats.OpenTickets);
        Assert.Equal(0, result.Value.Portfolio.TotalUnits);
        Assert.Equal(0, result.Value.Portfolio.OccupiedUnits);
        Assert.Equal(0, result.Value.Portfolio.AvailableUnits);
        Assert.Equal(0, result.Value.Portfolio.MaintenanceUnits);
        Assert.Empty(result.Value.Properties);
        Assert.Empty(result.Value.RecentActivity);
        Assert.Equal(
            [
                new DashboardIncomeHistoryItemResponse("2025-09", 0m),
                new DashboardIncomeHistoryItemResponse("2025-10", 0m),
                new DashboardIncomeHistoryItemResponse("2025-11", 0m),
                new DashboardIncomeHistoryItemResponse("2025-12", 0m),
                new DashboardIncomeHistoryItemResponse("2026-01", 0m),
                new DashboardIncomeHistoryItemResponse("2026-02", 0m),
            ],
            result.Value.IncomeHistory);
    }

    [Fact]
    public async Task Handle_WithPropertyHavingOnlyInactiveUnits_ShouldReturnZeroPropertyOccupancy()
    {
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero));
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var organization = Organization.Create("Rentura Test", Slug.Create("rentura-test").Value).Value;
        dbContext.Organizations.Add(organization);

        var property = Property.Create(
            organization.Id,
            "Edificio Nuevo",
            Address.Create("Mitre 450", "Salta").Value).Value;
        var unit = property.AddUnit("1A", Money.Create(100000m, Currency.Ars).Value).Value;
        property.ArchiveUnit(unit.Id, hasActiveLeases: false, hasOpenTickets: false);
        dbContext.Properties.Add(property);

        await dbContext.SaveChangesAsync();

        var currentUser = new FakeCurrentUser(Guid.NewGuid(), organization.Id.Value, UserRole.Owner);
        var handler = new GetDashboardSummaryQueryHandler(dbContext, currentUser, timeProvider);

        var result = await handler.Handle(new GetDashboardSummaryQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var item = Assert.Single(result.Value.Properties);
        Assert.Equal(0, item.Units);
        Assert.Equal(0, item.Occupancy);
        Assert.Equal(0, result.Value.Stats.Occupancy);
        Assert.Equal(0, result.Value.Portfolio.TotalUnits);
    }

    [Fact]
    public async Task Handle_WhenUserIsNotAuthenticated_ShouldReturnUnauthorizedError()
    {
        var timeProvider = new FakeTimeProvider();
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var handler = new GetDashboardSummaryQueryHandler(dbContext, new FakeCurrentUser(), timeProvider);

        var result = await handler.Handle(new GetDashboardSummaryQuery(), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Unauthorized, result.Error.Type);
    }

    private static RentalPayment CreatePayment(
        OrganizationId organizationId,
        LeaseId leaseId,
        UserId createdById,
        string periodLabel,
        decimal amount,
        DateTimeOffset dueAt,
        PaymentCategory category = PaymentCategory.Rent,
        string provider = "") =>
        RentalPayment.Create(
            organizationId,
            leaseId,
            createdById,
            category,
            provider,
            periodLabel,
            Money.Create(amount, Currency.Ars).Value,
            dueAt).Value;
}
