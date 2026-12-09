using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;

namespace Rentura.Domain.UnitTests.Leasing;

public sealed class LeaseTests
{
    [Fact]
    public void Lease_CreateAndLifecycle_ShouldValidateTermsAndOverlap()
    {
        var startsAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var endsAt = startsAt.AddYears(1);
        var rent = Money.Create(320_000m).Value;
        var deposit = Money.Create(320_000m).Value;

        var invalidAdjustment = Lease.Create(
            OrganizationId.New(),
            UnitId.New(),
            UserId.New(),
            startsAt,
            endsAt,
            rent,
            deposit,
            adjustmentIndex: AdjustmentIndex.Icl,
            adjustmentFrequencyMonths: 5);
        Assert.Equal(LeaseErrors.InvalidAdjustmentFrequency, invalidAdjustment.Error);

        var overlapOnCreate = Lease.Create(
            OrganizationId.New(),
            UnitId.New(),
            UserId.New(),
            startsAt,
            endsAt,
            rent,
            deposit,
            initialStatus: LeaseStatus.Active,
            hasOverlappingActiveLease: true);
        Assert.Equal(LeaseErrors.ActiveLeaseOverlap, overlapOnCreate.Error);

        var lease = Lease.Create(
            OrganizationId.New(),
            UnitId.New(),
            UserId.New(),
            startsAt,
            endsAt,
            rent,
            deposit,
            dueDay: 10,
            adjustmentIndex: AdjustmentIndex.Ipc,
            adjustmentFrequencyMonths: 3,
            roundingRule: RoundingRule.HundredPesos,
            initialStatus: LeaseStatus.Draft).Value;

        Assert.True(lease.OverlapsWith(endsAt, endsAt.AddDays(5)));
        Assert.False(lease.OverlapsWith(endsAt.AddDays(1), endsAt.AddDays(5)));

        Assert.Equal(LeaseErrors.ActiveLeaseOverlap, lease.Activate(hasOverlappingActiveLease: true).Error);
        Assert.True(lease.Activate(hasOverlappingActiveLease: false).IsSuccess);
        Assert.Equal(LeaseStatus.Active, lease.Status);

        Assert.True(lease.Terminate().IsSuccess);
        Assert.Equal(LeaseStatus.Terminated, lease.Status);

        Assert.Equal(
            LeaseErrors.TerminatedCannotBeModified,
            lease.UpdateTerms(
                startsAt,
                endsAt,
                rent,
                deposit,
                10,
                AdjustmentIndex.None,
                null,
                RoundingRule.None).Error);
    }

    [Fact]
    public void Lease_Create_ShouldValidateIdentitiesDatesAmountsAndDueDay()
    {
        var startsAt = new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero);
        var endsAt = startsAt.AddMonths(12);
        var validRent = Money.Create(250_000m).Value;
        var zeroRent = Money.Zero();
        var usdDeposit = Money.Create(100m, Currency.Create("USD").Value).Value;

        Assert.Equal(
            LeaseErrors.InvalidOrganization,
            Lease.Create(default, UnitId.New(), UserId.New(), startsAt, endsAt, validRent).Error);
        Assert.Equal(
            LeaseErrors.InvalidUnit,
            Lease.Create(OrganizationId.New(), default, UserId.New(), startsAt, endsAt, validRent).Error);
        Assert.Equal(
            LeaseErrors.InvalidTenant,
            Lease.Create(OrganizationId.New(), UnitId.New(), default, startsAt, endsAt, validRent).Error);

        Assert.Equal(
            LeaseErrors.InvalidInitialStatus,
            Lease.Create(
                OrganizationId.New(),
                UnitId.New(),
                UserId.New(),
                startsAt,
                endsAt,
                validRent,
                initialStatus: LeaseStatus.Expired).Error);

        Assert.Equal(
            LeaseErrors.InvalidDates,
            Lease.Create(OrganizationId.New(), UnitId.New(), UserId.New(), startsAt, startsAt, validRent).Error);

        Assert.Equal(
            LeaseErrors.InvalidMonthlyRent,
            Lease.Create(OrganizationId.New(), UnitId.New(), UserId.New(), startsAt, endsAt, zeroRent).Error);

        Assert.Equal(
            LeaseErrors.CurrencyMismatch,
            Lease.Create(OrganizationId.New(), UnitId.New(), UserId.New(), startsAt, endsAt, validRent, usdDeposit).Error);

        Assert.Equal(
            LeaseErrors.InvalidDueDay,
            Lease.Create(OrganizationId.New(), UnitId.New(), UserId.New(), startsAt, endsAt, validRent, dueDay: 29).Error);
    }

    [Fact]
    public void Lease_ChangeStatusAndOverlap_ShouldEnforceStateTransitions()
    {
        var startsAt = new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero);
        var endsAt = startsAt.AddYears(1);
        var rent = Money.Create(300_000m).Value;

        var lease = Lease.Create(
            OrganizationId.New(),
            UnitId.New(),
            UserId.New(),
            startsAt,
            endsAt,
            rent,
            adjustmentIndex: AdjustmentIndex.None,
            adjustmentFrequencyMonths: 6,
            initialStatus: LeaseStatus.Draft).Value;

        Assert.Null(lease.AdjustmentFrequencyMonths);
        Assert.True(lease.ChangeStatus(LeaseStatus.Draft).IsSuccess);
        Assert.Equal(LeaseErrors.CannotExpireNonActive, lease.Expire().Error);
        Assert.Equal(LeaseErrors.InvalidStatus, lease.ChangeStatus(LeaseStatus.Expired).Error);

        Assert.True(lease.ChangeStatus(LeaseStatus.Active, hasOverlappingActiveLease: false).IsSuccess);
        Assert.Equal(LeaseStatus.Active, lease.Status);
        Assert.Equal(LeaseErrors.CannotRevertToDraft, lease.ChangeStatus(LeaseStatus.Draft).Error);
        Assert.Equal(LeaseErrors.ActiveLeaseOverlap, lease.EnsureNoActiveOverlap(hasOverlappingActiveLease: true).Error);
        Assert.Equal(LeaseErrors.ActiveLeaseOverlap, lease.ChangeStatus(LeaseStatus.Active, hasOverlappingActiveLease: true).Error);

        Assert.True(lease.Expire().IsSuccess);
        Assert.Equal(LeaseStatus.Expired, lease.Status);
        Assert.Equal(LeaseErrors.CannotRevertToDraft, lease.ChangeStatus(LeaseStatus.Draft).Error);
        Assert.True(lease.ChangeStatus(LeaseStatus.Active, hasOverlappingActiveLease: false).IsSuccess);
        Assert.Equal(LeaseStatus.Active, lease.Status);

        Assert.True(lease.ChangeStatus(LeaseStatus.Terminated).IsSuccess);
        Assert.Equal(LeaseStatus.Terminated, lease.Status);
        Assert.Equal(LeaseErrors.TerminatedCannotBeModified, lease.ChangeStatus(LeaseStatus.Active).Error);
        Assert.Equal(LeaseErrors.TerminatedCannotBeModified, lease.Terminate().Error);
    }
}
