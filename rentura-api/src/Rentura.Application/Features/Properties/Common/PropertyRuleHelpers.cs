using Microsoft.EntityFrameworkCore;
using Rentura.Domain.Common;
using Rentura.Domain.Leasing;
using Rentura.Domain.Maintenance;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Properties.Common;

internal static class PropertyRuleHelpers
{
    public static Task<bool> HasActivePropertyLeasesAsync(
        RenturaDbContext dbContext,
        OrganizationId organizationId,
        IReadOnlyCollection<UnitId> unitIds,
        CancellationToken cancellationToken)
    {
        if (unitIds.Count == 0)
        {
            return Task.FromResult(false);
        }

        return dbContext.Leases
            .AsNoTracking()
            .AnyAsync(
                lease => lease.OrganizationId == organizationId &&
                         lease.Status == LeaseStatus.Active &&
                         unitIds.Contains(lease.UnitId),
                cancellationToken);
    }

    public static Task<bool> HasActiveUnitLeasesAsync(
        RenturaDbContext dbContext,
        OrganizationId organizationId,
        UnitId unitId,
        CancellationToken cancellationToken) =>
        dbContext.Leases
            .AsNoTracking()
            .AnyAsync(
                lease => lease.OrganizationId == organizationId &&
                         lease.UnitId == unitId &&
                         lease.Status == LeaseStatus.Active,
                cancellationToken);

    public static Task<bool> HasOpenUnitTicketsAsync(
        RenturaDbContext dbContext,
        OrganizationId organizationId,
        UnitId unitId,
        CancellationToken cancellationToken) =>
        dbContext.MaintenanceTickets
            .AsNoTracking()
            .AnyAsync(
                ticket => ticket.OrganizationId == organizationId &&
                          ticket.UnitId == unitId &&
                          ticket.Status != TicketStatus.Resolved &&
                          ticket.Status != TicketStatus.Cancelled,
                cancellationToken);

    public static Result<Money> CreatePositiveRentMoney(decimal? amount, Currency? currency = null)
    {
        if (!amount.HasValue || amount.Value <= 0m)
        {
            return PropertyErrors.InvalidMonthlyRent;
        }

        var moneyResult = Money.Create(amount.Value, currency);
        if (moneyResult.IsFailure || moneyResult.Value.Amount <= 0m)
        {
            return PropertyErrors.InvalidMonthlyRent;
        }

        return moneyResult.Value;
    }
}
