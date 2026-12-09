using Microsoft.EntityFrameworkCore;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.Domain.Payments;
using Rentura.Persistence;

namespace Rentura.Application.Features.Payments.Common;

internal static class PaymentViewQuery
{
    public static async Task<IReadOnlyList<PaymentResponse>> ListAsync(
        RenturaDbContext dbContext,
        OrganizationId organizationId,
        UserId? tenantId,
        PaymentStatus? status,
        PaymentCategory? category,
        LeaseId? leaseId,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken)
    {
        var query =
            from payment in dbContext.RentalPayments.AsNoTracking()
            join lease in dbContext.Leases.AsNoTracking() on payment.LeaseId equals lease.Id
            join unit in dbContext.Units.AsNoTracking() on lease.UnitId equals unit.Id
            join property in dbContext.Properties.AsNoTracking() on unit.PropertyId equals property.Id
            join tenant in dbContext.Users.AsNoTracking() on lease.TenantId equals tenant.Id
            where payment.OrganizationId == organizationId &&
                  lease.OrganizationId == organizationId &&
                  property.OrganizationId == organizationId
            select new
            {
                payment.Id,
                payment.Category,
                payment.Provider,
                payment.PeriodLabel,
                payment.Description,
                AmountValue = payment.Amount.Amount,
                AmountCurrency = payment.Amount.Currency,
                payment.DueAt,
                payment.PaidAt,
                payment.Reference,
                payment.Status,
                payment.LeaseId,
                LeaseTenantId = lease.TenantId,
                PropertyName = property.Name,
                UnitNumber = unit.Number,
                TenantId = tenant.Id,
                TenantName = tenant.Name,
                TenantEmail = tenant.Email,
                payment.CreatedAt,
            };

        if (tenantId.HasValue)
        {
            var filterTenantId = tenantId.Value;
            query = query.Where(row => row.LeaseTenantId == filterTenantId);
        }

        if (status.HasValue)
        {
            var filterStatus = status.Value;
            query = query.Where(row => row.Status == filterStatus);
        }

        if (category.HasValue)
        {
            var filterCategory = category.Value;
            query = query.Where(row => row.Category == filterCategory);
        }

        if (leaseId.HasValue)
        {
            var filterLeaseId = leaseId.Value;
            query = query.Where(row => row.LeaseId == filterLeaseId);
        }

        var rows = await query
            .OrderByDescending(row => row.DueAt)
            .ThenByDescending(row => row.CreatedAt)
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new PaymentResponse(
                row.Id.Value,
                row.Category,
                row.Provider,
                row.PeriodLabel,
                row.Description,
                row.AmountValue,
                row.AmountCurrency.Code,
                row.DueAt,
                row.PaidAt,
                row.Reference,
                row.Status,
                row.Status == PaymentStatus.Pending && row.DueAt < utcNow,
                row.LeaseId.Value,
                row.PropertyName,
                row.UnitNumber,
                new PaymentTenantResponse(
                    row.TenantId.Value,
                    row.TenantName.Value,
                    row.TenantEmail.Value),
                row.CreatedAt))
            .ToList();
    }

    public static async Task<PaymentResponse?> GetByIdAsync(
        RenturaDbContext dbContext,
        OrganizationId organizationId,
        RentalPaymentId paymentId,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken)
    {
        var row = await (
            from payment in dbContext.RentalPayments.AsNoTracking()
            join lease in dbContext.Leases.AsNoTracking() on payment.LeaseId equals lease.Id
            join unit in dbContext.Units.AsNoTracking() on lease.UnitId equals unit.Id
            join property in dbContext.Properties.AsNoTracking() on unit.PropertyId equals property.Id
            join tenant in dbContext.Users.AsNoTracking() on lease.TenantId equals tenant.Id
            where payment.Id == paymentId &&
                  payment.OrganizationId == organizationId &&
                  lease.OrganizationId == organizationId &&
                  property.OrganizationId == organizationId
            select new
            {
                payment.Id,
                payment.Category,
                payment.Provider,
                payment.PeriodLabel,
                payment.Description,
                AmountValue = payment.Amount.Amount,
                AmountCurrency = payment.Amount.Currency,
                payment.DueAt,
                payment.PaidAt,
                payment.Reference,
                payment.Status,
                payment.LeaseId,
                PropertyName = property.Name,
                UnitNumber = unit.Number,
                TenantId = tenant.Id,
                TenantName = tenant.Name,
                TenantEmail = tenant.Email,
                payment.CreatedAt,
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return null;
        }

        return new PaymentResponse(
            row.Id.Value,
            row.Category,
            row.Provider,
            row.PeriodLabel,
            row.Description,
            row.AmountValue,
            row.AmountCurrency.Code,
            row.DueAt,
            row.PaidAt,
            row.Reference,
            row.Status,
            row.Status == PaymentStatus.Pending && row.DueAt < utcNow,
            row.LeaseId.Value,
            row.PropertyName,
            row.UnitNumber,
            new PaymentTenantResponse(
                row.TenantId.Value,
                row.TenantName.Value,
                row.TenantEmail.Value),
            row.CreatedAt);
    }
}
