using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.Domain.Payments;
using Rentura.Domain.Payments.Events;
using Rentura.SharedKernel;

namespace Rentura.Domain.UnitTests.Payments;

public sealed class RentalPaymentTests
{
    [Fact]
    public void RentalPayment_CreateUpdatePayAndCancel_ShouldRaiseEventsAndEnforceRules()
    {
        var dueAt = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
        var amount = Money.Create(320_000m).Value;

        var invalidRentPeriod = RentalPayment.Create(
            OrganizationId.New(),
            LeaseId.New(),
            UserId.New(),
            PaymentCategory.Rent,
            "",
            "Diciembre 2026",
            amount,
            dueAt);
        Assert.Equal(RentalPaymentErrors.InvalidRentPeriodFormat, invalidRentPeriod.Error);

        var missingUtilityProvider = RentalPayment.Create(
            OrganizationId.New(),
            LeaseId.New(),
            UserId.New(),
            PaymentCategory.Utility,
            " ",
            "2026-12",
            amount,
            dueAt);
        Assert.Equal(RentalPaymentErrors.MissingUtilityProvider, missingUtilityProvider.Error);

        var payment = RentalPayment.Create(
            OrganizationId.New(),
            LeaseId.New(),
            UserId.New(),
            PaymentCategory.Rent,
            null,
            "2026-12",
            amount,
            dueAt,
            "Alquiler diciembre",
            "REF-01").Value;

        Assert.Contains(payment.DomainEvents, evt => evt is RentChargeCreatedDomainEvent);
        Assert.False(payment.IsOverdueAt(dueAt));
        Assert.True(payment.IsOverdueAt(dueAt.AddSeconds(1)));

        var wrongDueDay = payment.UpdateDetails(
            amount,
            new DateTimeOffset(2026, 12, 11, 12, 0, 0, TimeSpan.Zero),
            "Alquiler",
            "REF-01",
            leaseDueDay: 10);
        Assert.Equal(ErrorType.Validation, wrongDueDay.Error.Type);

        var paidAt = dueAt.AddDays(-1);
        Assert.True(payment.MarkAsPaid(paidAt, null, UserId.New()).IsSuccess);
        Assert.Equal(PaymentStatus.Paid, payment.Status);
        Assert.Equal("REF-01", payment.Reference);
        Assert.Contains(payment.DomainEvents, evt => evt is PaymentMarkedAsPaidDomainEvent);

        Assert.Equal(RentalPaymentErrors.OnlyPendingCanBeCancelled, payment.Cancel().Error);
    }

    [Fact]
    public void ResolveRentDueDate_ShouldValidateFormatAndDaysInMonth()
    {
        var valid = RentalPayment.ResolveRentDueDate(" 2026-02 ", 10);
        Assert.True(valid.IsSuccess);
        Assert.Equal(new DateTimeOffset(2026, 2, 10, 12, 0, 0, TimeSpan.Zero), valid.Value);

        var empty = RentalPayment.ResolveRentDueDate(" ", 10);
        Assert.Equal(RentalPaymentErrors.InvalidPeriodLabel, empty.Error);

        var invalidFormat = RentalPayment.ResolveRentDueDate("2026-13", 10);
        Assert.Equal(RentalPaymentErrors.InvalidRentPeriodFormat, invalidFormat.Error);

        var invalidDay = RentalPayment.ResolveRentDueDate("2026-02", 30);
        Assert.Equal(RentalPaymentErrors.RentDueDayNotInPeriod, invalidDay.Error);
    }

    [Fact]
    public void Create_WithInvalidLengthsOrAmount_ShouldReturnExpectedErrors()
    {
        var dueAt = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
        var validAmount = Money.Create(15_000m).Value;

        var zeroAmount = RentalPayment.Create(
            OrganizationId.New(),
            LeaseId.New(),
            UserId.New(),
            PaymentCategory.Other,
            null,
            "Extra",
            Money.Zero(),
            dueAt);
        Assert.Equal(RentalPaymentErrors.InvalidAmount, zeroAmount.Error);

        var longPeriod = RentalPayment.Create(
            OrganizationId.New(),
            LeaseId.New(),
            UserId.New(),
            PaymentCategory.Other,
            null,
            new string('a', RentalPayment.MaxPeriodLabelLength + 1),
            validAmount,
            dueAt);
        Assert.Equal(RentalPaymentErrors.InvalidPeriodLabel, longPeriod.Error);

        var longProvider = RentalPayment.Create(
            OrganizationId.New(),
            LeaseId.New(),
            UserId.New(),
            PaymentCategory.Utility,
            new string('p', RentalPayment.MaxProviderLength + 1),
            "2026-12",
            validAmount,
            dueAt);
        Assert.Equal(RentalPaymentErrors.ProviderTooLong, longProvider.Error);

        var longDescription = RentalPayment.Create(
            OrganizationId.New(),
            LeaseId.New(),
            UserId.New(),
            PaymentCategory.Other,
            null,
            "2026-12",
            validAmount,
            dueAt,
            new string('d', RentalPayment.MaxDescriptionLength + 1));
        Assert.Equal(RentalPaymentErrors.DescriptionTooLong, longDescription.Error);

        var longReference = RentalPayment.Create(
            OrganizationId.New(),
            LeaseId.New(),
            UserId.New(),
            PaymentCategory.Other,
            null,
            "2026-12",
            validAmount,
            dueAt,
            reference: new string('r', RentalPayment.MaxReferenceLength + 1));
        Assert.Equal(RentalPaymentErrors.ReferenceTooLong, longReference.Error);
    }

    [Fact]
    public void UpdateDetailsAndCancel_ShouldEnforceStateAndCurrencyRules()
    {
        var dueAt = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
        var payment = RentalPayment.Create(
            OrganizationId.New(),
            LeaseId.New(),
            UserId.New(),
            PaymentCategory.Utility,
            "EDET",
            "2026-12",
            Money.Create(25_000m, Currency.Ars).Value,
            dueAt).Value;

        var usdAmount = Money.Create(100m, Currency.Create("USD").Value).Value;
        var currencyMismatch = payment.UpdateDetails(usdAmount, dueAt, null, null);
        Assert.Equal(RentalPaymentErrors.CurrencyMismatch, currencyMismatch.Error);

        var updatedAmount = Money.Create(28_500m, Currency.Ars).Value;
        var newDueAt = dueAt.AddDays(5);
        var updated = payment.UpdateDetails(updatedAmount, newDueAt, "  Boleta luz  ", "  FAC-99 ");
        Assert.True(updated.IsSuccess);
        Assert.Equal(28_500m, payment.Amount.Amount);
        Assert.Equal(newDueAt, payment.DueAt);
        Assert.Equal("Boleta luz", payment.Description);
        Assert.Equal("FAC-99", payment.Reference);

        Assert.True(payment.Cancel().IsSuccess);
        Assert.Equal(PaymentStatus.Cancelled, payment.Status);
        Assert.False(payment.IsOverdueAt(newDueAt.AddDays(10)));

        Assert.Equal(RentalPaymentErrors.OnlyPendingCanBeEdited, payment.UpdateDetails(updatedAmount, newDueAt, null, null).Error);
        Assert.Equal(RentalPaymentErrors.OnlyPendingCanBePaid, payment.MarkAsPaid(newDueAt).Error);
        Assert.Equal(RentalPaymentErrors.OnlyPendingCanBeCancelled, payment.Cancel().Error);
    }
}
