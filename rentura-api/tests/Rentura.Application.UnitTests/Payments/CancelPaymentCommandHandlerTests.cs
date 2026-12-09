using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Payments.CancelPayment;
using Rentura.Application.Features.Payments.Common;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Identity;
using Rentura.Domain.Payments;

namespace Rentura.Application.UnitTests.Payments;

public sealed class CancelPaymentCommandHandlerTests
{
    [Fact]
    public async Task Handle_PendingPayment_ShouldCancelAndReturnUpdatedView()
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
            new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));

        var currentUser = new FakeCurrentUser(graph.Owner.Id.Value, graph.Organization.Id.Value, UserRole.Owner);
        var handler = new CancelPaymentCommandHandler(dbContext, currentUser, timeProvider);

        var result = await handler.Handle(new CancelPaymentCommand(payment.Id.Value), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(PaymentStatus.Cancelled, result.Value.Status);
        Assert.False(result.Value.IsOverdue);
    }

    [Fact]
    public async Task Handle_AlreadyPaidOrOtherOrg_ShouldReturnExpectedError()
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
            PaymentCategory.Rent,
            "",
            "2026-12",
            320_000m,
            new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));
        payment.MarkAsPaid(now, null, graph.Owner.Id);

        var otherPayment = await PaymentTestDataBuilder.SeedPaymentAsync(
            dbContext,
            otherGraph,
            PaymentCategory.Rent,
            "",
            "2026-12",
            320_000m,
            new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));
        await dbContext.SaveChangesAsync();

        var currentUser = new FakeCurrentUser(graph.Owner.Id.Value, graph.Organization.Id.Value, UserRole.Owner);
        var handler = new CancelPaymentCommandHandler(dbContext, currentUser, timeProvider);

        var cancelPaid = await handler.Handle(new CancelPaymentCommand(payment.Id.Value), CancellationToken.None);
        Assert.Equal(RentalPaymentErrors.OnlyPendingCanBeCancelled, cancelPaid.Error);

        var crossOrg = await handler.Handle(new CancelPaymentCommand(otherPayment.Id.Value), CancellationToken.None);
        Assert.Equal(PaymentErrors.NotFound, crossOrg.Error);
    }
}
