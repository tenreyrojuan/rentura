using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Payments.Common;
using Rentura.Application.Features.Payments.UpdatePayment;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Identity;
using Rentura.Domain.Payments;

namespace Rentura.Application.UnitTests.Payments;

public sealed class UpdatePaymentCommandHandlerTests
{
    [Fact]
    public async Task Handle_WithPartialFields_ShouldUpdateProvidedFieldsAndPreserveOthers()
    {
        var now = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var graph = await PaymentTestDataBuilder.SeedOrganizationWithLeaseAsync(dbContext, dueDay: 10);
        var dueAt = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
        var payment = await PaymentTestDataBuilder.SeedPaymentAsync(
            dbContext, graph, PaymentCategory.Rent, "", "2026-12", 320_000m, dueAt, "Inicial", "REF-1");

        var currentUser = new FakeCurrentUser(graph.Owner.Id.Value, graph.Organization.Id.Value, UserRole.Owner);
        var handler = new UpdatePaymentCommandHandler(dbContext, currentUser, timeProvider);

        var result = await handler.Handle(
            new UpdatePaymentCommand(payment.Id.Value, null, 340_000m, null, null),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(340_000m, result.Value.Amount);
        Assert.Equal("Inicial", result.Value.Description);
        Assert.Equal("REF-1", result.Value.Reference);
        Assert.Equal(dueAt, result.Value.DueAt);
    }

    [Fact]
    public async Task Handle_WithRentWrongDueDayOrNoFieldsOrNonPending_ShouldReturnExpectedErrors()
    {
        var now = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(timeProvider);

        var graph = await PaymentTestDataBuilder.SeedOrganizationWithLeaseAsync(dbContext, dueDay: 10);
        var otherGraph = await PaymentTestDataBuilder.SeedOrganizationWithLeaseAsync(
            dbContext, "org-2", "other@rentura.local", "4A");
        var dueAt = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
        var payment = await PaymentTestDataBuilder.SeedPaymentAsync(
            dbContext, graph, PaymentCategory.Rent, "", "2026-12", 320_000m, dueAt);
        var otherPayment = await PaymentTestDataBuilder.SeedPaymentAsync(
            dbContext, otherGraph, PaymentCategory.Rent, "", "2026-12", 320_000m, dueAt);

        var currentUser = new FakeCurrentUser(graph.Owner.Id.Value, graph.Organization.Id.Value, UserRole.Owner);
        var handler = new UpdatePaymentCommandHandler(dbContext, currentUser, timeProvider);

        var emptyUpdate = await handler.Handle(
            new UpdatePaymentCommand(payment.Id.Value, null, null, null, null),
            CancellationToken.None);
        Assert.Equal(PaymentErrors.NoFieldsToUpdate, emptyUpdate.Error);

        var crossOrg = await handler.Handle(
            new UpdatePaymentCommand(otherPayment.Id.Value, "Editado", null, null, null),
            CancellationToken.None);
        Assert.Equal(PaymentErrors.NotFound, crossOrg.Error);

        var wrongDay = await handler.Handle(
            new UpdatePaymentCommand(payment.Id.Value, null, null, "2026-12-15T12:00:00.000Z", null),
            CancellationToken.None);
        Assert.Equal(RentalPaymentErrors.InvalidRentDueDay(10), wrongDay.Error);

        payment.MarkAsPaid(now, null, graph.Owner.Id);
        await dbContext.SaveChangesAsync();

        var editPaid = await handler.Handle(
            new UpdatePaymentCommand(payment.Id.Value, "Editado", null, null, null),
            CancellationToken.None);
        Assert.Equal(RentalPaymentErrors.OnlyPendingCanBeEdited, editPaid.Error);
    }
}
