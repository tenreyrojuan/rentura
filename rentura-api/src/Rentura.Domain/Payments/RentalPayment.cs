using System.Globalization;
using System.Text.RegularExpressions;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.Domain.Payments.Events;
using Rentura.SharedKernel;

namespace Rentura.Domain.Payments;

public sealed class RentalPayment : AggregateRoot<RentalPaymentId>, IAuditableEntity
{
    public const int MaxProviderLength = 80;
    public const int MaxPeriodLabelLength = 80;
    public const int MaxDescriptionLength = 500;
    public const int MaxReferenceLength = 120;

    private static readonly Regex RentPeriodPattern = new(
        @"^(\d{4})-(0[1-9]|1[0-2])$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private RentalPayment()
    {
        Provider = string.Empty;
        PeriodLabel = string.Empty;
        Amount = Money.Zero();
    }

    private RentalPayment(
        RentalPaymentId id,
        OrganizationId organizationId,
        LeaseId leaseId,
        UserId createdById,
        PaymentCategory category,
        string provider,
        string periodLabel,
        string? description,
        Money amount,
        DateTimeOffset dueAt,
        string? reference)
        : base(id)
    {
        OrganizationId = organizationId;
        LeaseId = leaseId;
        CreatedById = createdById;
        Category = category;
        Provider = provider;
        PeriodLabel = periodLabel;
        Description = description;
        Amount = amount with { };
        DueAt = dueAt;
        Reference = reference;
        Status = PaymentStatus.Pending;
    }

    public OrganizationId OrganizationId { get; private set; }

    public LeaseId LeaseId { get; private set; }

    public UserId CreatedById { get; private set; }

    public PaymentCategory Category { get; private set; }

    public string Provider { get; private set; }

    public string PeriodLabel { get; private set; }

    public string? Description { get; private set; }

    public Money Amount { get; private set; }

    public DateTimeOffset DueAt { get; private set; }

    public DateTimeOffset? PaidAt { get; private set; }

    public string? Reference { get; private set; }

    public PaymentStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static Result<DateTimeOffset> ResolveRentDueDate(string? periodLabel, int dueDay)
    {
        if (string.IsNullOrWhiteSpace(periodLabel))
        {
            return RentalPaymentErrors.InvalidPeriodLabel;
        }

        var normalizedPeriod = periodLabel.Trim();
        var match = RentPeriodPattern.Match(normalizedPeriod);
        if (!match.Success)
        {
            return RentalPaymentErrors.InvalidRentPeriodFormat;
        }

        var year = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        var month = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);

        if (dueDay < 1 || dueDay > DateTime.DaysInMonth(year, month))
        {
            return RentalPaymentErrors.RentDueDayNotInPeriod;
        }

        return new DateTimeOffset(year, month, dueDay, 12, 0, 0, TimeSpan.Zero);
    }

    public static Result<RentalPayment> Create(
        OrganizationId organizationId,
        LeaseId leaseId,
        UserId createdById,
        PaymentCategory category,
        string? provider,
        string? periodLabel,
        Money amount,
        DateTimeOffset dueAt,
        string? description = null,
        string? reference = null)
    {
        ArgumentNullException.ThrowIfNull(amount);

        var basicValidation = Guard.FirstFailureOrSuccess(
            Guard.Against(organizationId == default, RentalPaymentErrors.InvalidOrganization),
            Guard.Against(leaseId == default, RentalPaymentErrors.InvalidLease),
            Guard.Against(createdById == default, RentalPaymentErrors.InvalidCreator),
            Guard.Against(!Enum.IsDefined(category), RentalPaymentErrors.InvalidCategory),
            Guard.AgainstNullOrWhiteSpace(periodLabel, RentalPaymentErrors.InvalidPeriodLabel),
            Guard.Against(amount.Amount <= 0m, RentalPaymentErrors.InvalidAmount));

        if (basicValidation.IsFailure)
        {
            return basicValidation.Error;
        }

        var normalizedPeriod = periodLabel!.Trim();
        if (normalizedPeriod.Length > MaxPeriodLabelLength)
        {
            return RentalPaymentErrors.InvalidPeriodLabel;
        }

        if (category == PaymentCategory.Rent && !RentPeriodPattern.IsMatch(normalizedPeriod))
        {
            return RentalPaymentErrors.InvalidRentPeriodFormat;
        }

        var normalizedProvider = provider?.Trim() ?? string.Empty;
        if (category == PaymentCategory.Utility && string.IsNullOrEmpty(normalizedProvider))
        {
            return RentalPaymentErrors.MissingUtilityProvider;
        }

        if (normalizedProvider.Length > MaxProviderLength)
        {
            return RentalPaymentErrors.ProviderTooLong;
        }

        var descriptionCheck = NormalizeOptionalText(
            description,
            MaxDescriptionLength,
            RentalPaymentErrors.DescriptionTooLong);
        if (descriptionCheck.IsFailure)
        {
            return descriptionCheck.Error;
        }

        var referenceCheck = NormalizeOptionalText(
            reference,
            MaxReferenceLength,
            RentalPaymentErrors.ReferenceTooLong);
        if (referenceCheck.IsFailure)
        {
            return referenceCheck.Error;
        }

        var payment = new RentalPayment(
            RentalPaymentId.New(),
            organizationId,
            leaseId,
            createdById,
            category,
            normalizedProvider,
            normalizedPeriod,
            descriptionCheck.Value,
            amount with { },
            dueAt,
            referenceCheck.Value);

        payment.Raise(new RentChargeCreatedDomainEvent(
            payment.Id,
            payment.OrganizationId,
            payment.LeaseId,
            payment.CreatedById));

        return payment;
    }

    public Result UpdateDetails(
        Money amount,
        DateTimeOffset dueAt,
        string? description,
        string? reference,
        int? leaseDueDay = null)
    {
        ArgumentNullException.ThrowIfNull(amount);

        if (Status != PaymentStatus.Pending)
        {
            return RentalPaymentErrors.OnlyPendingCanBeEdited;
        }

        if (amount.Currency != Amount.Currency)
        {
            return RentalPaymentErrors.CurrencyMismatch;
        }

        if (amount.Amount <= 0m)
        {
            return RentalPaymentErrors.InvalidAmount;
        }

        if (Category == PaymentCategory.Rent &&
            leaseDueDay.HasValue &&
            dueAt.UtcDateTime.Day != leaseDueDay.Value)
        {
            return RentalPaymentErrors.InvalidRentDueDay(leaseDueDay.Value);
        }

        var descriptionCheck = NormalizeOptionalText(
            description,
            MaxDescriptionLength,
            RentalPaymentErrors.DescriptionTooLong);
        if (descriptionCheck.IsFailure)
        {
            return descriptionCheck.Error;
        }

        var referenceCheck = NormalizeOptionalText(
            reference,
            MaxReferenceLength,
            RentalPaymentErrors.ReferenceTooLong);
        if (referenceCheck.IsFailure)
        {
            return referenceCheck.Error;
        }

        Amount = amount with { };
        DueAt = dueAt;
        Description = descriptionCheck.Value;
        Reference = referenceCheck.Value;

        return Result.Success();
    }

    public Result MarkAsPaid(DateTimeOffset paidAt, string? reference = null, UserId? recordedById = null)
    {
        if (Status != PaymentStatus.Pending)
        {
            return RentalPaymentErrors.OnlyPendingCanBePaid;
        }

        if (reference is not null)
        {
            var referenceCheck = NormalizeOptionalText(
                reference,
                MaxReferenceLength,
                RentalPaymentErrors.ReferenceTooLong);
            if (referenceCheck.IsFailure)
            {
                return referenceCheck.Error;
            }

            if (referenceCheck.Value is not null)
            {
                Reference = referenceCheck.Value;
            }
        }

        Status = PaymentStatus.Paid;
        PaidAt = paidAt;

        Raise(new PaymentMarkedAsPaidDomainEvent(
            Id,
            OrganizationId,
            LeaseId,
            recordedById,
            paidAt));

        return Result.Success();
    }

    public Result Cancel()
    {
        if (Status != PaymentStatus.Pending)
        {
            return RentalPaymentErrors.OnlyPendingCanBeCancelled;
        }

        Status = PaymentStatus.Cancelled;
        return Result.Success();
    }

    public bool IsOverdueAt(DateTimeOffset now) =>
        Status == PaymentStatus.Pending && DueAt < now;

    private static Result<string?> NormalizeOptionalText(
        string? value,
        int maxLength,
        Error error)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result.Success<string?>(null);
        }

        var trimmed = value.Trim();
        return trimmed.Length > maxLength
            ? error
            : Result.Success<string?>(trimmed);
    }
}
