using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Leasing.Common;

internal static class LeasePersistenceHelper
{
    public static Result EnsureAuthenticated(ICurrentUser currentUser)
    {
        if (!currentUser.IsAuthenticated ||
            currentUser.OrganizationId == Guid.Empty ||
            currentUser.UserId == Guid.Empty)
        {
            return LeasingErrors.Unauthenticated;
        }

        return Result.Success();
    }

    public static Result EnsureOwner(ICurrentUser currentUser)
    {
        var authCheck = EnsureAuthenticated(currentUser);
        if (authCheck.IsFailure)
        {
            return authCheck;
        }

        if (currentUser.Role != UserRole.Owner)
        {
            return LeasingErrors.OwnerRoleRequired;
        }

        return Result.Success();
    }

    public static Task<bool> HasOverlappingActiveLeaseAsync(
        RenturaDbContext dbContext,
        OrganizationId organizationId,
        UnitId unitId,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        LeaseId? excludedLeaseId,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Leases
            .AsNoTracking()
            .Where(lease =>
                lease.OrganizationId == organizationId &&
                lease.UnitId == unitId &&
                lease.Status == LeaseStatus.Active &&
                lease.StartsAt <= endsAt &&
                lease.EndsAt >= startsAt);

        if (excludedLeaseId.HasValue)
        {
            var excludedId = excludedLeaseId.Value;
            query = query.Where(lease => lease.Id != excludedId);
        }

        return query.AnyAsync(cancellationToken);
    }

    public static async Task<Result> ReleaseUnitIfNoOtherActiveLeaseAsync(
        RenturaDbContext dbContext,
        OrganizationId organizationId,
        UnitId unitId,
        LeaseId excludedLeaseId,
        CancellationToken cancellationToken)
    {
        var hasOtherActiveLease = await dbContext.Leases
            .AsNoTracking()
            .AnyAsync(
                lease =>
                    lease.Id != excludedLeaseId &&
                    lease.OrganizationId == organizationId &&
                    lease.UnitId == unitId &&
                    lease.Status == LeaseStatus.Active,
                cancellationToken);

        if (hasOtherActiveLease)
        {
            return Result.Success();
        }

        var property = await dbContext.Properties
            .Include(candidate => candidate.Units)
            .FirstOrDefaultAsync(
                candidate =>
                    candidate.OrganizationId == organizationId &&
                    candidate.Units.Any(unit => unit.Id == unitId),
                cancellationToken);

        if (property is null)
        {
            return LeasingErrors.UnitNotAvailable;
        }

        return property.ReleaseUnit(unitId);
    }

    public static async Task<Result> OccupyUnitAsync(
        RenturaDbContext dbContext,
        OrganizationId organizationId,
        UnitId unitId,
        CancellationToken cancellationToken)
    {
        var property = await dbContext.Properties
            .Include(candidate => candidate.Units)
            .FirstOrDefaultAsync(
                candidate =>
                    candidate.OrganizationId == organizationId &&
                    candidate.Units.Any(unit => unit.Id == unitId),
                cancellationToken);

        if (property is null)
        {
            return LeasingErrors.UnitNotAvailable;
        }

        return property.MarkUnitOccupied(unitId);
    }

    public static async Task<Result> TerminateLeaseAsync(
        RenturaDbContext dbContext,
        OrganizationId organizationId,
        Lease lease,
        CancellationToken cancellationToken)
    {
        var previousStatus = lease.Status;
        var terminateResult = lease.Terminate();
        if (terminateResult.IsFailure)
        {
            return terminateResult;
        }

        if (previousStatus == LeaseStatus.Active)
        {
            return await ReleaseUnitIfNoOtherActiveLeaseAsync(
                dbContext,
                organizationId,
                lease.UnitId,
                lease.Id,
                cancellationToken);
        }

        return Result.Success();
    }

    public static async Task<IReadOnlyList<LeaseResponse>> QueryLeasesAsync(
        RenturaDbContext dbContext,
        OrganizationId organizationId,
        UserId? tenantId,
        LeaseId? leaseId,
        CancellationToken cancellationToken)
    {
        var leasesQuery = dbContext.Leases
            .AsNoTracking()
            .Where(lease => lease.OrganizationId == organizationId);

        if (tenantId.HasValue)
        {
            var targetTenantId = tenantId.Value;
            leasesQuery = leasesQuery.Where(lease => lease.TenantId == targetTenantId);
        }

        if (leaseId.HasValue)
        {
            var targetLeaseId = leaseId.Value;
            leasesQuery = leasesQuery.Where(lease => lease.Id == targetLeaseId);
        }

        var rows = await (
            from lease in leasesQuery
            join unit in dbContext.Units.AsNoTracking() on lease.UnitId equals unit.Id
            join property in dbContext.Properties.AsNoTracking() on unit.PropertyId equals property.Id
            join tenant in dbContext.Users.AsNoTracking() on lease.TenantId equals tenant.Id
            where property.OrganizationId == organizationId
            orderby lease.EndsAt
            select new
            {
                lease.Id,
                lease.Status,
                lease.StartsAt,
                lease.EndsAt,
                MonthlyRentAmount = lease.MonthlyRent.Amount,
                Currency = lease.MonthlyRent.Currency,
                DepositAmount = lease.Deposit.Amount,
                lease.DueDay,
                lease.AdjustmentIndex,
                lease.AdjustmentFrequencyMonths,
                lease.RoundingRule,
                UnitId = unit.Id,
                UnitNumber = unit.Number,
                PropertyName = property.Name,
                AddressStreet = property.Address.Street,
                AddressCity = property.Address.City,
                TenantId = tenant.Id,
                TenantName = tenant.Name,
                TenantEmail = tenant.Email,
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new LeaseResponse(
                row.Id.Value,
                row.Status,
                row.StartsAt,
                row.EndsAt,
                row.MonthlyRentAmount,
                row.DepositAmount,
                row.Currency.Code,
                row.DueDay,
                row.AdjustmentIndex,
                row.AdjustmentFrequencyMonths,
                row.RoundingRule,
                new LeaseUnitResponse(
                    row.UnitId.Value,
                    row.UnitNumber,
                    row.PropertyName,
                    row.AddressStreet,
                    row.AddressCity),
                new LeaseTenantResponse(
                    row.TenantId.Value,
                    row.TenantName.Value,
                    row.TenantEmail.Value)))
            .ToList();
    }

    public static async Task<Result<LeaseResponse>> GetLeaseResponseAsync(
        RenturaDbContext dbContext,
        OrganizationId organizationId,
        LeaseId leaseId,
        CancellationToken cancellationToken)
    {
        var results = await QueryLeasesAsync(dbContext, organizationId, tenantId: null, leaseId, cancellationToken);
        return results.Count == 0
            ? LeasingErrors.NotFound
            : results[0];
    }
}
