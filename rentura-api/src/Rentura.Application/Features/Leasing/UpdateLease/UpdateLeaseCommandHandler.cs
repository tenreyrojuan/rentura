using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Leasing.Common;
using Rentura.Domain.Common;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Leasing.UpdateLease;

internal sealed class UpdateLeaseCommandHandler : ICommandHandler<UpdateLeaseCommand, LeaseResponse>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public UpdateLeaseCommandHandler(RenturaDbContext dbContext, ICurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(currentUser);

        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<Result<LeaseResponse>> Handle(
        UpdateLeaseCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var ownerCheck = LeasePersistenceHelper.EnsureOwner(_currentUser);
        if (ownerCheck.IsFailure)
        {
            return ownerCheck.Error;
        }

        var parsedResult = ParseAndValidateCommand(command);
        if (parsedResult.IsFailure)
        {
            return parsedResult.Error;
        }

        if (command.LeaseId == Guid.Empty)
        {
            return LeasingErrors.NotFound;
        }

        var organizationId = OrganizationId.From(_currentUser.OrganizationId);
        var leaseId = LeaseId.From(command.LeaseId);

        var lease = await _dbContext.Leases
            .SingleOrDefaultAsync(
                candidate => candidate.Id == leaseId && candidate.OrganizationId == organizationId,
                cancellationToken);

        if (lease is null)
        {
            return LeasingErrors.NotFound;
        }

        if (lease.Status == LeaseStatus.Terminated)
        {
            return LeaseErrors.TerminatedCannotBeModified;
        }

        var (
            parsedStartsAt,
            parsedEndsAt,
            parsedCurrency,
            parsedAdjustmentIndex,
            parsedRoundingRule,
            parsedStatus,
            datesProvided,
            hasTermUpdates) = parsedResult.Value;

        var previousStatus = lease.Status;
        var targetStatus = parsedStatus ?? previousStatus;

        if (targetStatus == LeaseStatus.Draft && previousStatus != LeaseStatus.Draft)
        {
            return LeaseErrors.CannotRevertToDraft;
        }

        var effectiveStartsAt = parsedStartsAt ?? lease.StartsAt;
        var effectiveEndsAt = parsedEndsAt ?? lease.EndsAt;

        Money? effectiveMonthlyRent = null;
        Money? effectiveDeposit = null;
        var effectiveDueDay = command.DueDay ?? lease.DueDay;
        var effectiveAdjustmentIndex = parsedAdjustmentIndex ?? lease.AdjustmentIndex;
        var effectiveAdjustmentFrequencyMonths =
            command.AdjustmentFrequencyMonths ?? lease.AdjustmentFrequencyMonths;
        var effectiveRoundingRule = parsedRoundingRule ?? lease.RoundingRule;

        if (hasTermUpdates)
        {
            var effectiveCurrency = parsedCurrency ?? lease.Currency;
            var moneyPairResult = LeaseInputParser.CreateMoneyPair(
                command.MonthlyRent ?? lease.MonthlyRent.Amount,
                command.Deposit ?? lease.Deposit.Amount,
                effectiveCurrency);

            if (moneyPairResult.IsFailure)
            {
                return moneyPairResult.Error;
            }

            (effectiveMonthlyRent, effectiveDeposit) = moneyPairResult.Value;

            var termsCheck = Lease.ValidateTerms(
                effectiveStartsAt,
                effectiveEndsAt,
                effectiveMonthlyRent,
                effectiveDeposit,
                effectiveDueDay,
                effectiveAdjustmentIndex,
                effectiveAdjustmentFrequencyMonths,
                effectiveRoundingRule);

            if (termsCheck.IsFailure)
            {
                return termsCheck.Error;
            }
        }

        var needsOverlapCheck = targetStatus == LeaseStatus.Active &&
            (previousStatus != LeaseStatus.Active || datesProvided);

        var hasOverlappingActiveLease = needsOverlapCheck &&
            await LeasePersistenceHelper.HasOverlappingActiveLeaseAsync(
                _dbContext,
                organizationId,
                lease.UnitId,
                effectiveStartsAt,
                effectiveEndsAt,
                lease.Id,
                cancellationToken);

        if (hasOverlappingActiveLease)
        {
            return LeaseErrors.ActiveLeaseOverlap;
        }

        if (targetStatus == LeaseStatus.Active && previousStatus != LeaseStatus.Active)
        {
            var occupyResult = await LeasePersistenceHelper.OccupyUnitAsync(
                _dbContext,
                organizationId,
                lease.UnitId,
                cancellationToken);

            if (occupyResult.IsFailure)
            {
                return occupyResult.Error;
            }
        }

        if (hasTermUpdates)
        {
            var updateTermsResult = lease.UpdateTerms(
                effectiveStartsAt,
                effectiveEndsAt,
                effectiveMonthlyRent!,
                effectiveDeposit!,
                effectiveDueDay,
                effectiveAdjustmentIndex,
                effectiveAdjustmentFrequencyMonths,
                effectiveRoundingRule);

            if (updateTermsResult.IsFailure)
            {
                return updateTermsResult.Error;
            }
        }

        if (targetStatus == LeaseStatus.Terminated)
        {
            var terminateResult = await LeasePersistenceHelper.TerminateLeaseAsync(
                _dbContext,
                organizationId,
                lease,
                cancellationToken);

            if (terminateResult.IsFailure)
            {
                return terminateResult.Error;
            }
        }
        else
        {
            var statusResult = lease.ChangeStatus(targetStatus, hasOverlappingActiveLease: false);
            if (statusResult.IsFailure)
            {
                return statusResult.Error;
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return await LeasePersistenceHelper.GetLeaseResponseAsync(
            _dbContext,
            organizationId,
            lease.Id,
            cancellationToken);
    }

    private static Result<(
        DateTimeOffset? StartsAt,
        DateTimeOffset? EndsAt,
        Currency? Currency,
        AdjustmentIndex? AdjustmentIndex,
        RoundingRule? RoundingRule,
        LeaseStatus? Status,
        bool DatesProvided,
        bool HasTermUpdates)> ParseAndValidateCommand(UpdateLeaseCommand command)
    {
        var hasTermUpdates =
            command.StartsAt is not null ||
            command.EndsAt is not null ||
            command.MonthlyRent.HasValue ||
            command.Deposit.HasValue ||
            command.Currency is not null ||
            command.DueDay.HasValue ||
            command.AdjustmentIndex is not null ||
            command.AdjustmentFrequencyMonths.HasValue ||
            command.RoundingRule is not null;

        if (!hasTermUpdates && command.Status is null)
        {
            return LeasingErrors.NothingToUpdate;
        }

        var datesProvided = command.StartsAt is not null || command.EndsAt is not null;
        DateTimeOffset? parsedStartsAt = null;
        DateTimeOffset? parsedEndsAt = null;

        if (datesProvided)
        {
            if (command.StartsAt is null || command.EndsAt is null)
            {
                return LeasingErrors.BothDatesRequired;
            }

            if (!LeaseInputParser.TryParseUtcDateTimeOffset(command.StartsAt, out var startsAt) ||
                !LeaseInputParser.TryParseUtcDateTimeOffset(command.EndsAt, out var endsAt) ||
                endsAt <= startsAt)
            {
                return LeaseErrors.InvalidDates;
            }

            parsedStartsAt = startsAt;
            parsedEndsAt = endsAt;
        }

        if (command.MonthlyRent.HasValue && command.MonthlyRent.Value <= 0m)
        {
            return LeaseErrors.InvalidMonthlyRent;
        }

        if (command.Deposit.HasValue && command.Deposit.Value < 0m)
        {
            return LeaseErrors.InvalidDeposit;
        }

        Currency? parsedCurrency = null;
        if (command.Currency is not null)
        {
            var currencyResult = Currency.Create(command.Currency);
            if (currencyResult.IsFailure)
            {
                return currencyResult.Error;
            }

            parsedCurrency = currencyResult.Value;
        }

        if (command.DueDay.HasValue &&
            (command.DueDay.Value < Lease.MinDueDay || command.DueDay.Value > Lease.MaxDueDay))
        {
            return LeaseErrors.InvalidDueDay;
        }

        AdjustmentIndex? parsedAdjustmentIndex = null;
        if (command.AdjustmentIndex is not null)
        {
            if (!LeaseInputParser.TryParseAdjustmentIndex(command.AdjustmentIndex, out var adjustmentIndex))
            {
                return LeaseErrors.InvalidAdjustmentConfiguration;
            }

            parsedAdjustmentIndex = adjustmentIndex;
        }

        RoundingRule? parsedRoundingRule = null;
        if (command.RoundingRule is not null)
        {
            if (!LeaseInputParser.TryParseRoundingRule(command.RoundingRule, out var roundingRule))
            {
                return LeaseErrors.InvalidAdjustmentConfiguration;
            }

            parsedRoundingRule = roundingRule;
        }

        LeaseStatus? parsedStatus = null;
        if (command.Status is not null)
        {
            if (!LeaseInputParser.TryParseLeaseStatus(command.Status, out var status) ||
                status is not (LeaseStatus.Draft or LeaseStatus.Active or LeaseStatus.Terminated))
            {
                return LeaseErrors.InvalidStatus;
            }

            parsedStatus = status;
        }

        return (
            parsedStartsAt,
            parsedEndsAt,
            parsedCurrency,
            parsedAdjustmentIndex,
            parsedRoundingRule,
            parsedStatus,
            datesProvided,
            hasTermUpdates);
    }
}
