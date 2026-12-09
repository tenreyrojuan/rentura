using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;
using Rentura.SharedKernel;

namespace Rentura.Domain.Leasing;

public sealed class Lease : AggregateRoot<LeaseId>, ICreatedEntity
{
    public const int MinDueDay = 1;
    public const int MaxDueDay = 28;
    public const int DefaultDueDay = 10;

    private static readonly int[] AllowedAdjustmentFrequencies = [1, 2, 3, 4, 6, 12];

    private Lease()
    {
        MonthlyRent = Money.Zero();
        Deposit = Money.Zero();
    }

    private Lease(
        LeaseId id,
        OrganizationId organizationId,
        UnitId unitId,
        UserId tenantId,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        Money monthlyRent,
        Money deposit,
        int dueDay,
        AdjustmentIndex adjustmentIndex,
        int? adjustmentFrequencyMonths,
        RoundingRule roundingRule,
        LeaseStatus status)
        : base(id)
    {
        OrganizationId = organizationId;
        UnitId = unitId;
        TenantId = tenantId;
        StartsAt = startsAt;
        EndsAt = endsAt;
        MonthlyRent = monthlyRent;
        Deposit = deposit;
        DueDay = dueDay;
        AdjustmentIndex = adjustmentIndex;
        AdjustmentFrequencyMonths = adjustmentFrequencyMonths;
        RoundingRule = roundingRule;
        Status = status;
    }

    public OrganizationId OrganizationId { get; private set; }

    public UnitId UnitId { get; private set; }

    public UserId TenantId { get; private set; }

    public DateTimeOffset StartsAt { get; private set; }

    public DateTimeOffset EndsAt { get; private set; }

    public Money MonthlyRent { get; private set; }

    public Money Deposit { get; private set; }

    public Currency Currency => MonthlyRent.Currency;

    public int DueDay { get; private set; }

    public AdjustmentIndex AdjustmentIndex { get; private set; }

    public int? AdjustmentFrequencyMonths { get; private set; }

    public RoundingRule RoundingRule { get; private set; }

    public LeaseStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static Result<Lease> Create(
        OrganizationId organizationId,
        UnitId unitId,
        UserId tenantId,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        Money monthlyRent,
        Money? deposit = null,
        int dueDay = DefaultDueDay,
        AdjustmentIndex adjustmentIndex = AdjustmentIndex.None,
        int? adjustmentFrequencyMonths = null,
        RoundingRule roundingRule = RoundingRule.None,
        LeaseStatus initialStatus = LeaseStatus.Draft,
        bool hasOverlappingActiveLease = false)
    {
        ArgumentNullException.ThrowIfNull(monthlyRent);

        var effectiveDeposit = deposit ?? Money.Zero(monthlyRent.Currency);

        var identityCheck = Guard.FirstFailureOrSuccess(
            Guard.Against(organizationId == default, LeaseErrors.InvalidOrganization),
            Guard.Against(unitId == default, LeaseErrors.InvalidUnit),
            Guard.Against(tenantId == default, LeaseErrors.InvalidTenant));

        if (identityCheck.IsFailure)
        {
            return identityCheck.Error;
        }

        if (initialStatus is not (LeaseStatus.Draft or LeaseStatus.Active))
        {
            return LeaseErrors.InvalidInitialStatus;
        }

        if (initialStatus == LeaseStatus.Active && hasOverlappingActiveLease)
        {
            return LeaseErrors.ActiveLeaseOverlap;
        }

        var termsCheck = ValidateTerms(
            startsAt,
            endsAt,
            monthlyRent,
            effectiveDeposit,
            dueDay,
            adjustmentIndex,
            adjustmentFrequencyMonths,
            roundingRule);

        if (termsCheck.IsFailure)
        {
            return termsCheck.Error;
        }

        var normalizedFrequency = adjustmentIndex == AdjustmentIndex.None
            ? null
            : adjustmentFrequencyMonths;

        return new Lease(
            LeaseId.New(),
            organizationId,
            unitId,
            tenantId,
            startsAt,
            endsAt,
            monthlyRent with { },
            effectiveDeposit with { },
            dueDay,
            adjustmentIndex,
            normalizedFrequency,
            roundingRule,
            initialStatus);
    }

    public static Result ValidateTerms(
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        Money monthlyRent,
        Money deposit,
        int dueDay,
        AdjustmentIndex adjustmentIndex,
        int? adjustmentFrequencyMonths,
        RoundingRule roundingRule)
    {
        ArgumentNullException.ThrowIfNull(monthlyRent);
        ArgumentNullException.ThrowIfNull(deposit);

        var baseValidation = Guard.FirstFailureOrSuccess(
            Guard.Against(endsAt <= startsAt, LeaseErrors.InvalidDates),
            Guard.Against(monthlyRent.Amount <= 0m, LeaseErrors.InvalidMonthlyRent),
            Guard.Against(deposit.Amount < 0m, LeaseErrors.InvalidDeposit),
            Guard.Against(monthlyRent.Currency != deposit.Currency, LeaseErrors.CurrencyMismatch),
            Guard.AgainstOutOfRange(dueDay, MinDueDay, MaxDueDay, LeaseErrors.InvalidDueDay),
            Guard.Against(!Enum.IsDefined(adjustmentIndex), LeaseErrors.InvalidAdjustmentConfiguration),
            Guard.Against(!Enum.IsDefined(roundingRule), LeaseErrors.InvalidAdjustmentConfiguration));

        if (baseValidation.IsFailure)
        {
            return baseValidation;
        }

        if (adjustmentIndex != AdjustmentIndex.None &&
            (!adjustmentFrequencyMonths.HasValue ||
             !AllowedAdjustmentFrequencies.Contains(adjustmentFrequencyMonths.Value)))
        {
            return LeaseErrors.InvalidAdjustmentFrequency;
        }

        return Result.Success();
    }

    public Result UpdateTerms(
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        Money monthlyRent,
        Money deposit,
        int dueDay,
        AdjustmentIndex adjustmentIndex,
        int? adjustmentFrequencyMonths,
        RoundingRule roundingRule)
    {
        ArgumentNullException.ThrowIfNull(monthlyRent);
        ArgumentNullException.ThrowIfNull(deposit);

        if (Status == LeaseStatus.Terminated)
        {
            return LeaseErrors.TerminatedCannotBeModified;
        }

        var termsCheck = ValidateTerms(
            startsAt,
            endsAt,
            monthlyRent,
            deposit,
            dueDay,
            adjustmentIndex,
            adjustmentFrequencyMonths,
            roundingRule);

        if (termsCheck.IsFailure)
        {
            return termsCheck.Error;
        }

        StartsAt = startsAt;
        EndsAt = endsAt;
        MonthlyRent = monthlyRent with { };
        Deposit = deposit with { };
        DueDay = dueDay;
        AdjustmentIndex = adjustmentIndex;
        AdjustmentFrequencyMonths = adjustmentIndex == AdjustmentIndex.None
            ? null
            : adjustmentFrequencyMonths;
        RoundingRule = roundingRule;

        return Result.Success();
    }

    public Result Activate(bool hasOverlappingActiveLease)
    {
        if (Status == LeaseStatus.Terminated)
        {
            return LeaseErrors.TerminatedCannotBeModified;
        }

        if (Status != LeaseStatus.Active && hasOverlappingActiveLease)
        {
            return LeaseErrors.ActiveLeaseOverlap;
        }

        Status = LeaseStatus.Active;
        return Result.Success();
    }

    public Result Terminate()
    {
        if (Status == LeaseStatus.Terminated)
        {
            return LeaseErrors.TerminatedCannotBeModified;
        }

        Status = LeaseStatus.Terminated;
        return Result.Success();
    }

    public Result Expire()
    {
        if (Status != LeaseStatus.Active)
        {
            return LeaseErrors.CannotExpireNonActive;
        }

        Status = LeaseStatus.Expired;
        return Result.Success();
    }

    public Result ChangeStatus(LeaseStatus targetStatus, bool hasOverlappingActiveLease = false)
    {
        if (Status == LeaseStatus.Terminated)
        {
            return LeaseErrors.TerminatedCannotBeModified;
        }

        switch (targetStatus)
        {
            case LeaseStatus.Draft:
                return Status == LeaseStatus.Draft
                    ? Result.Success()
                    : LeaseErrors.CannotRevertToDraft;

            case LeaseStatus.Active:
                var activateResult = Activate(hasOverlappingActiveLease);
                return activateResult.IsFailure
                    ? activateResult
                    : EnsureNoActiveOverlap(hasOverlappingActiveLease);

            case LeaseStatus.Terminated:
                return Terminate();

            default:
                return LeaseErrors.InvalidStatus;
        }
    }

    public Result EnsureNoActiveOverlap(bool hasOverlappingActiveLease)
    {
        if (Status == LeaseStatus.Active && hasOverlappingActiveLease)
        {
            return LeaseErrors.ActiveLeaseOverlap;
        }

        return Result.Success();
    }

    public bool OverlapsWith(DateTimeOffset startsAt, DateTimeOffset endsAt) =>
        StartsAt <= endsAt && EndsAt >= startsAt;
}
