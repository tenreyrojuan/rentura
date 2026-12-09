using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Payments.Common;
using Rentura.Application.Features.Payments.MarkPaymentPaid;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Identity;
using Rentura.Domain.Payments;

namespace Rentura.Application.UnitTests.Payments;

public sealed class MarkPaymentPaidCommandHandlerTests
{
    [Fact]
    public async Task Handle_PendingPayment_ShouldMarkAsPaidAndPreserveReferenceWhenOmitted()
    {
        var now = new DateTimeOffset(2026, 12, 5, 14, 30, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var graph = await PaymentTestDataBuilder.SeedOrganizationWithLeaseAsync(dbContext);
        var payment = await PaymentTestDataBuilder.SeedPaymentAsync(
            dbContext,
            graph,
            PaymentCategory.Rent,
            "",
            "2026-12",
            320_000m,
            new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero),
            reference: "REF-EXISTENTE");

        var currentUser = new FakeCurrentUser(graph.Owner.Id.Value, graph.Organization.Id.Value, UserRole.Owner);
        var handler = new MarkPaymentPaidCommandHandler(dbContext, currentUser, timeProvider);

        var result = await handler.Handle(
            new MarkPaymentPaidCommand(payment.Id.Value, null),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(PaymentStatus.Paid, result.Value.Status);
        Assert.Equal(now, result.Value.PaidAt);
        Assert.Equal("REF-EXISTENTE", result.Value.Reference);
        Assert.False(result.Value.IsOverdue);
    }

    [Fact]
    public async Task Handle_WithNewReferenceOrInvalidStateOrOtherOrg_ShouldBehavePerContract()
    {
        var now = new DateTimeOffset(2026, 12, 5, 14, 30, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var graph = await PaymentTestDataBuilder.SeedOrganizationWithLeaseAsync(dbContext);
        var otherGraph = await PaymentTestDataBuilder.SeedOrganizationWithLeaseAsync(
            dbContext, "org-2", "other@rentura.local", "4A");
        var payment = await PaymentTestDataBuilder.SeedPaymentAsync(
            dbContext,
            graph,
            PaymentCategory.Utility,
            "SAT",
            "2026-12",
            12_000m,
            new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));
        var otherPayment = await PaymentTestDataBuilder.SeedPaymentAsync(
            dbContext,
            otherGraph,
            PaymentCategory.Rent,
            "",
            "2026-12",
            320_000m,
            new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));

        var currentUser = new FakeCurrentUser(graph.Owner.Id.Value, graph.Organization.Id.Value, UserRole.Owner);
        var handler = new MarkPaymentPaidCommandHandler(dbContext, currentUser, timeProvider);

        var tooLongRef = await handler.Handle(
            new MarkPaymentPaidCommand(payment.Id.Value, new string('x', RentalPayment.MaxReferenceLength + 1)),
            CancellationToken.None);
        Assert.Equal(RentalPaymentErrors.ReferenceTooLong, tooLongRef.Error);

        var crossOrg = await handler.Handle(
            new MarkPaymentPaidCommand(otherPayment.Id.Value, "TRX-1"),
            CancellationToken.None);
        Assert.Equal(PaymentErrors.NotFound, crossOrg.Error);

        var paid = await handler.Handle(
            new MarkPaymentPaidCommand(payment.Id.Value, "  TRX-999  "),
            CancellationToken.None);
        Assert.True(paid.IsSuccess);
        Assert.Equal("TRX-999", paid.Value.Reference);

        var secondAttempt = await handler.Handle(
            new MarkPaymentPaidCommand(payment.Id.Value, "TRX-1000"),
            CancellationToken.None);
        Assert.Equal(RentalPaymentErrors.OnlyPendingCanBePaid, secondAttempt.Error);
    }
}
