using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Leasing.Common;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Leasing.CreateLease;

internal sealed class CreateLeaseCommandHandler : ICommandHandler<CreateLeaseCommand, LeaseResponse>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public CreateLeaseCommandHandler(RenturaDbContext dbContext, ICurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(currentUser);

        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<Result<LeaseResponse>> Handle(
        CreateLeaseCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var ownerCheck = LeasePersistenceHelper.EnsureOwner(_currentUser);
        if (ownerCheck.IsFailure)
        {
            return ownerCheck.Error;
        }

        if (!Guid.TryParse(command.UnitId, out var rawUnitId) || rawUnitId == Guid.Empty)
        {
            return LeaseErrors.InvalidUnit;
        }

        if (!Guid.TryParse(command.TenantId, out var rawTenantId) || rawTenantId == Guid.Empty)
        {
            return LeaseErrors.InvalidTenant;
        }

        if (!LeaseInputParser.TryParseUtcDateTimeOffset(command.StartsAt, out var startsAt) ||
            !LeaseInputParser.TryParseUtcDateTimeOffset(command.EndsAt, out var endsAt))
        {
            return LeaseErrors.InvalidDates;
        }

        var currencyResult = Currency.Create(command.Currency ?? Currency.DefaultCode);
        if (currencyResult.IsFailure)
        {
            return currencyResult.Error;
        }

        var moneyPairResult = LeaseInputParser.CreateMoneyPair(
            command.MonthlyRent ?? 0m,
            command.Deposit ?? 0m,
            currencyResult.Value);
        if (moneyPairResult.IsFailure)
        {
            return moneyPairResult.Error;
        }

        var adjustmentIndex = AdjustmentIndex.None;
        if (command.AdjustmentIndex is not null &&
            !LeaseInputParser.TryParseAdjustmentIndex(command.AdjustmentIndex, out adjustmentIndex))
        {
            return LeaseErrors.InvalidAdjustmentConfiguration;
        }

        var roundingRule = RoundingRule.None;
        if (command.RoundingRule is not null &&
            !LeaseInputParser.TryParseRoundingRule(command.RoundingRule, out roundingRule))
        {
            return LeaseErrors.InvalidAdjustmentConfiguration;
        }

        var initialStatus = LeaseStatus.Draft;
        if (command.Status is not null &&
            (!LeaseInputParser.TryParseLeaseStatus(command.Status, out initialStatus) ||
             initialStatus is not (LeaseStatus.Draft or LeaseStatus.Active)))
        {
            return LeaseErrors.InvalidInitialStatus;
        }

        var dueDay = command.DueDay ?? Lease.DefaultDueDay;
        var (monthlyRent, deposit) = moneyPairResult.Value;

        var termsCheck = Lease.ValidateTerms(
            startsAt,
            endsAt,
            monthlyRent,
            deposit,
            dueDay,
            adjustmentIndex,
            command.AdjustmentFrequencyMonths,
            roundingRule);

        if (termsCheck.IsFailure)
        {
            return termsCheck.Error;
        }

        var organizationId = OrganizationId.From(_currentUser.OrganizationId);
        var unitId = UnitId.From(rawUnitId);
        var tenantId = UserId.From(rawTenantId);

        var property = await _dbContext.Properties
            .Include(candidate => candidate.Units)
            .FirstOrDefaultAsync(
                candidate =>
                    candidate.OrganizationId == organizationId &&
                    candidate.Status == PropertyStatus.Active &&
                    candidate.Units.Any(unit => unit.Id == unitId && unit.Status != UnitStatus.Inactive),
                cancellationToken);

        if (property is null)
        {
            return LeasingErrors.UnitNotAvailable;
        }

        var tenantMembershipExists = await _dbContext.Memberships
            .AsNoTracking()
            .AnyAsync(
                membership =>
                    membership.OrganizationId == organizationId &&
                    membership.UserId == tenantId &&
                    membership.Role == UserRole.Tenant &&
                    membership.Status == MembershipStatus.Active,
                cancellationToken);

        if (!tenantMembershipExists)
        {
            return LeasingErrors.TenantNotInOrganization;
        }

        var hasOverlappingActiveLease = initialStatus == LeaseStatus.Active &&
            await LeasePersistenceHelper.HasOverlappingActiveLeaseAsync(
                _dbContext,
                organizationId,
                unitId,
                startsAt,
                endsAt,
                excludedLeaseId: null,
                cancellationToken);

        var leaseResult = Lease.Create(
            organizationId,
            unitId,
            tenantId,
            startsAt,
            endsAt,
            monthlyRent,
            deposit,
            dueDay,
            adjustmentIndex,
            command.AdjustmentFrequencyMonths,
            roundingRule,
            initialStatus,
            hasOverlappingActiveLease);

        if (leaseResult.IsFailure)
        {
            return leaseResult.Error;
        }

        if (initialStatus == LeaseStatus.Active)
        {
            var occupyResult = property.MarkUnitOccupied(unitId);
            if (occupyResult.IsFailure)
            {
                return occupyResult.Error;
            }
        }

        var lease = leaseResult.Value;
        _dbContext.Leases.Add(lease);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await LeasePersistenceHelper.GetLeaseResponseAsync(
            _dbContext,
            organizationId,
            lease.Id,
            cancellationToken);
    }
}
