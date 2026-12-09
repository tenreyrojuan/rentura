using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Payments.Common;
using Rentura.Application.Features.Payments.CreatePayment;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Payments;
using Rentura.SharedKernel;

namespace Rentura.Application.UnitTests.Payments;

public sealed class CreatePaymentCommandHandlerTests
{
    [Fact]
    public async Task Handle_RentChargeWithoutAmountOrDueAt_ShouldUseLeaseDefaultsAndComputeDueDate()
    {
        var now = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var graph = await PaymentTestDataBuilder.SeedOrganizationWithLeaseAsync(
            dbContext,
            monthlyRent: 350_000m,
            dueDay: 10);
        var currentUser = new FakeCurrentUser(graph.Owner.Id.Value, graph.Organization.Id.Value, UserRole.Owner);
        var handler = new CreatePaymentCommandHandler(dbContext, currentUser, timeProvider);

        var result = await handler.Handle(
            new CreatePaymentCommand(
                graph.Lease.Id.Value.ToString(),
                null,
                null,
                " 2026-12 ",
                "  Alquiler diciembre  ",
                null,
                null,
                "  REF-100 "),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(PaymentCategory.Rent, result.Value.Category);
        Assert.Equal(string.Empty, result.Value.Provider);
        Assert.Equal("2026-12", result.Value.PeriodLabel);
        Assert.Equal("Alquiler diciembre", result.Value.Description);
        Assert.Equal(350_000m, result.Value.Amount);
        Assert.Equal("ARS", result.Value.Currency);
        Assert.Equal(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero), result.Value.DueAt);
        Assert.Equal("REF-100", result.Value.Reference);
        Assert.Equal(PaymentStatus.Pending, result.Value.Status);
        Assert.False(result.Value.IsOverdue);
    }

    [Fact]
    public async Task Handle_UtilityCharge_ShouldRequireProviderAndDueAt()
    {
        var now = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var graph = await PaymentTestDataBuilder.SeedOrganizationWithLeaseAsync(dbContext);
        var currentUser = new FakeCurrentUser(graph.Owner.Id.Value, graph.Organization.Id.Value, UserRole.Owner);
        var handler = new CreatePaymentCommandHandler(dbContext, currentUser, timeProvider);

        var missingProvider = await handler.Handle(
            new CreatePaymentCommand(
                graph.Lease.Id.Value.ToString(),
                "UTILITY",
                " ",
                "2026-12",
                null,
                25_000m,
                "2026-12-20T12:00:00.000Z",
                null),
            CancellationToken.None);
        Assert.Equal(RentalPaymentErrors.MissingUtilityProvider, missingProvider.Error);

        var missingDueAt = await handler.Handle(
            new CreatePaymentCommand(
                graph.Lease.Id.Value.ToString(),
                "UTILITY",
                "EDET",
                "2026-12",
                null,
                25_000m,
                null,
                null),
            CancellationToken.None);
        Assert.Equal(PaymentErrors.MissingDueDate, missingDueAt.Error);

        var invalidDueAt = await handler.Handle(
            new CreatePaymentCommand(
                graph.Lease.Id.Value.ToString(),
                "UTILITY",
                "EDET",
                "2026-12",
                null,
                25_000m,
                "fecha-invalida",
                null),
            CancellationToken.None);
        Assert.Equal(PaymentErrors.InvalidDueDate, invalidDueAt.Error);

        var created = await handler.Handle(
            new CreatePaymentCommand(
                graph.Lease.Id.Value.ToString(),
                "UTILITY",
                "EDET",
                "2026-12",
                "Factura luz",
                25_000m,
                "2026-12-20T12:00:00.000Z",
                null),
            CancellationToken.None);

        Assert.True(created.IsSuccess);
        Assert.Equal(PaymentCategory.Utility, created.Value.Category);
        Assert.Equal("EDET", created.Value.Provider);
        Assert.Equal(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero), created.Value.DueAt);
    }

    [Fact]
    public async Task Handle_DuplicateTupleIncludingCancelled_ShouldReturnConflict()
    {
        var now = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var graph = await PaymentTestDataBuilder.SeedOrganizationWithLeaseAsync(dbContext);
        var existing = await PaymentTestDataBuilder.SeedPaymentAsync(
            dbContext,
            graph,
            PaymentCategory.Rent,
            "",
            "2026-12",
            320_000m,
            new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));
        existing.Cancel();
        await dbContext.SaveChangesAsync();

        var currentUser = new FakeCurrentUser(graph.Owner.Id.Value, graph.Organization.Id.Value, UserRole.Owner);
        var handler = new CreatePaymentCommandHandler(dbContext, currentUser, timeProvider);

        var duplicate = await handler.Handle(
            new CreatePaymentCommand(
                graph.Lease.Id.Value.ToString(),
                "RENT",
                "",
                "2026-12",
                null,
                null,
                null,
                null),
            CancellationToken.None);

        Assert.True(duplicate.IsFailure);
        Assert.Equal(PaymentErrors.DuplicateCharge, duplicate.Error);
        Assert.Equal(ErrorType.Conflict, duplicate.Error.Type);
    }

    [Fact]
    public async Task Handle_WithOtherOrgOrInactiveLease_ShouldReturnActiveLeaseNotFound()
    {
        var now = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var org1 = await PaymentTestDataBuilder.SeedOrganizationWithLeaseAsync(
            dbContext,
            "org-1",
            leaseStatus: LeaseStatus.Draft);
        var org2 = await PaymentTestDataBuilder.SeedOrganizationWithLeaseAsync(
            dbContext,
            "org-2",
            "other@rentura.local",
            "4C",
            leaseStatus: LeaseStatus.Active);

        var currentUser = new FakeCurrentUser(org1.Owner.Id.Value, org1.Organization.Id.Value, UserRole.Owner);
        var handler = new CreatePaymentCommandHandler(dbContext, currentUser, timeProvider);

        var draftResult = await handler.Handle(
            new CreatePaymentCommand(org1.Lease.Id.Value.ToString(), "RENT", null, "2026-12", null, null, null, null),
            CancellationToken.None);
        Assert.Equal(PaymentErrors.ActiveLeaseNotFound, draftResult.Error);

        var crossOrgResult = await handler.Handle(
            new CreatePaymentCommand(org2.Lease.Id.Value.ToString(), "RENT", null, "2026-12", null, null, null, null),
            CancellationToken.None);
        Assert.Equal(PaymentErrors.ActiveLeaseNotFound, crossOrgResult.Error);
    }

    [Fact]
    public async Task Handle_WithValidationErrors_ShouldReturnExactSpanishMessages()
    {
        var now = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var graph = await PaymentTestDataBuilder.SeedOrganizationWithLeaseAsync(dbContext);
        var currentUser = new FakeCurrentUser(graph.Owner.Id.Value, graph.Organization.Id.Value, UserRole.Owner);
        var handler = new CreatePaymentCommandHandler(dbContext, currentUser, timeProvider);

        var missingLeaseOrPeriod = await handler.Handle(
            new CreatePaymentCommand("", "RENT", null, "2026-12", null, null, null, null),
            CancellationToken.None);
        Assert.Equal(RentalPaymentErrors.InvalidPeriodLabel, missingLeaseOrPeriod.Error);

        var invalidCategory = await handler.Handle(
            new CreatePaymentCommand(graph.Lease.Id.Value.ToString(), "INVALID", null, "2026-12", null, null, null, null),
            CancellationToken.None);
        Assert.Equal(RentalPaymentErrors.InvalidCategory, invalidCategory.Error);

        var zeroAmount = await handler.Handle(
            new CreatePaymentCommand(graph.Lease.Id.Value.ToString(), "RENT", null, "2026-12", null, 0m, null, null),
            CancellationToken.None);
        Assert.Equal(RentalPaymentErrors.InvalidAmount, zeroAmount.Error);

        var badRentPeriod = await handler.Handle(
            new CreatePaymentCommand(graph.Lease.Id.Value.ToString(), "RENT", null, "Diciembre", null, null, null, null),
            CancellationToken.None);
        Assert.Equal(RentalPaymentErrors.InvalidRentPeriodFormat, badRentPeriod.Error);
    }
}
