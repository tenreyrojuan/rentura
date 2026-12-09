using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Payments.GetPayments;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Payments;

namespace Rentura.Application.UnitTests.Payments;

public sealed class GetPaymentsQueryHandlerTests
{
    [Fact]
    public async Task Handle_AsOwner_ShouldReturnAllOrganizationPaymentsOrderedByDueAtDescThenCreatedAtDesc()
    {
        var now = new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var graph = await PaymentTestDataBuilder.SeedOrganizationWithLeaseAsync(dbContext, "org-1");
        var otherOrgGraph = await PaymentTestDataBuilder.SeedOrganizationWithLeaseAsync(
            dbContext,
            "org-2",
            "otro@rentura.local",
            "3B");

        var earlierDue = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
        var laterDue = new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

        var p1 = await PaymentTestDataBuilder.SeedPaymentAsync(
            dbContext, graph, PaymentCategory.Rent, "", "2026-12", 320_000m, earlierDue);
        timeProvider.Advance(TimeSpan.FromMinutes(10));
        var p2 = await PaymentTestDataBuilder.SeedPaymentAsync(
            dbContext, graph, PaymentCategory.Utility, "EDET", "2026-12", 18_500m, earlierDue);
        var p3 = await PaymentTestDataBuilder.SeedPaymentAsync(
            dbContext, graph, PaymentCategory.Other, "", "2026-12", 5_000m, laterDue);
        await PaymentTestDataBuilder.SeedPaymentAsync(
            dbContext, otherOrgGraph, PaymentCategory.Rent, "", "2026-12", 400_000m, laterDue);

        var currentUser = new FakeCurrentUser(graph.Owner.Id.Value, graph.Organization.Id.Value, UserRole.Owner);
        var handler = new GetPaymentsQueryHandler(dbContext, currentUser, timeProvider);

        var result = await handler.Handle(new GetPaymentsQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.Value.Count);
        Assert.Equal(p3.Id.Value, result.Value[0].Id);
        Assert.Equal(p2.Id.Value, result.Value[1].Id);
        Assert.Equal(p1.Id.Value, result.Value[2].Id);

        Assert.False(result.Value[0].IsOverdue);
        Assert.True(result.Value[1].IsOverdue);
        Assert.True(result.Value[2].IsOverdue);
        Assert.Equal("Edificio Demo", result.Value[0].PropertyName);
        Assert.Equal("2A", result.Value[0].UnitNumber);
        Assert.Equal(graph.Tenant.Id.Value, result.Value[0].Tenant.Id);
        Assert.Equal("Sam Inquilino", result.Value[0].Tenant.Name);
        Assert.Equal("inquilino@rentura.local", result.Value[0].Tenant.Email);
    }

    [Fact]
    public async Task Handle_AsTenant_ShouldReturnOnlyPaymentsForOwnLeasesWithinOrganization()
    {
        var now = new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var graph = await PaymentTestDataBuilder.SeedOrganizationWithLeaseAsync(dbContext, "org-1");

        var secondTenant = User.Create(
            Email.Create("otro-inquilino@rentura.local").Value,
            PersonName.Create("Otro Inquilino").Value,
            "hashed").Value;
        secondTenant.AddMembership(graph.Organization.Id, UserRole.Tenant, MembershipStatus.Active);
        var secondUnit = graph.Property.AddUnit("2B", Money.Create(280_000m).Value).Value;
        graph.Property.MarkUnitOccupied(secondUnit.Id);
        var secondLease = Lease.Create(
            graph.Organization.Id,
            secondUnit.Id,
            secondTenant.Id,
            now.AddMonths(-1),
            now.AddYears(1),
            secondUnit.MonthlyRent,
            secondUnit.MonthlyRent,
            dueDay: 10,
            initialStatus: LeaseStatus.Active).Value;

        dbContext.Users.Add(secondTenant);
        dbContext.Leases.Add(secondLease);
        await dbContext.SaveChangesAsync();

        var ownPayment = await PaymentTestDataBuilder.SeedPaymentAsync(
            dbContext, graph, PaymentCategory.Rent, "", "2026-12", 320_000m, now.AddDays(5));

        var otherTenantPayment = RentalPayment.Create(
            graph.Organization.Id,
            secondLease.Id,
            graph.Owner.Id,
            PaymentCategory.Rent,
            "",
            "2026-12",
            secondLease.MonthlyRent,
            now.AddDays(5)).Value;
        dbContext.RentalPayments.Add(otherTenantPayment);
        await dbContext.SaveChangesAsync();

        var currentUser = new FakeCurrentUser(graph.Tenant.Id.Value, graph.Organization.Id.Value, UserRole.Tenant);
        var handler = new GetPaymentsQueryHandler(dbContext, currentUser, timeProvider);

        var result = await handler.Handle(new GetPaymentsQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var item = Assert.Single(result.Value);
        Assert.Equal(ownPayment.Id.Value, item.Id);
    }

    [Fact]
    public async Task Handle_WithQueryFilters_ShouldFilterByStatusCategoryAndLeaseId()
    {
        var now = new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var graph = await PaymentTestDataBuilder.SeedOrganizationWithLeaseAsync(dbContext, "org-1");
        var paidPayment = await PaymentTestDataBuilder.SeedPaymentAsync(
            dbContext, graph, PaymentCategory.Rent, "", "2026-11", 320_000m, now.AddDays(-5));
        paidPayment.MarkAsPaid(now.AddDays(-6), "TRX-1", graph.Owner.Id);

        var pendingUtility = await PaymentTestDataBuilder.SeedPaymentAsync(
            dbContext, graph, PaymentCategory.Utility, "SAT", "2026-12", 12_000m, now.AddDays(5));
        await dbContext.SaveChangesAsync();

        var currentUser = new FakeCurrentUser(graph.Owner.Id.Value, graph.Organization.Id.Value, UserRole.Owner);
        var handler = new GetPaymentsQueryHandler(dbContext, currentUser, timeProvider);

        var result = await handler.Handle(
            new GetPaymentsQuery(PaymentStatus.Pending, PaymentCategory.Utility, graph.Lease.Id.Value),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        var item = Assert.Single(result.Value);
        Assert.Equal(pendingUtility.Id.Value, item.Id);
    }
}
