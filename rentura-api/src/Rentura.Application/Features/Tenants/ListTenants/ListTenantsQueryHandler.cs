using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Tenants.ListTenants;

internal sealed class ListTenantsQueryHandler
    : IQueryHandler<ListTenantsQuery, IReadOnlyList<TenantResponse>>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public ListTenantsQueryHandler(RenturaDbContext dbContext, ICurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(currentUser);

        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<Result<IReadOnlyList<TenantResponse>>> Handle(
        ListTenantsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!_currentUser.IsAuthenticated || _currentUser.OrganizationId == Guid.Empty)
        {
            return TenantErrors.Unauthorized;
        }

        var organizationId = OrganizationId.From(_currentUser.OrganizationId);

        var tenantRows = await (
            from membership in _dbContext.Memberships.AsNoTracking()
            join user in _dbContext.Users.AsNoTracking()
                on membership.UserId equals user.Id
            where membership.OrganizationId == organizationId &&
                  membership.Role == UserRole.Tenant
            orderby membership.CreatedAt descending
            select new
            {
                user.Id,
                user.Name,
                user.Email,
                membership.Status,
                membership.CreatedAt,
            })
            .ToListAsync(cancellationToken);

        if (tenantRows.Count == 0)
        {
            return Array.Empty<TenantResponse>();
        }

        var tenantIds = tenantRows.Select(row => row.Id).ToList();

        var activeLeaseCounts = await _dbContext.Leases
            .AsNoTracking()
            .Where(lease =>
                lease.OrganizationId == organizationId &&
                lease.Status == LeaseStatus.Active &&
                tenantIds.Contains(lease.TenantId))
            .GroupBy(lease => lease.TenantId)
            .Select(group => new { TenantId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.TenantId, item => item.Count, cancellationToken);

        return tenantRows
            .Select(row => new TenantResponse(
                row.Id,
                row.Name.Value,
                row.Email.Value,
                row.Status,
                activeLeaseCounts.GetValueOrDefault(row.Id),
                row.CreatedAt))
            .ToList();
    }
}
