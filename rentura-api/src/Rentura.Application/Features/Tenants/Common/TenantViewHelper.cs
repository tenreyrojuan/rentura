using Microsoft.EntityFrameworkCore;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Tenants.Common;

internal static class TenantViewHelper
{
    public static async Task<Result<TenantResponse>> UpdateAndBuildResponseAsync(
        RenturaDbContext dbContext,
        OrganizationId organizationId,
        UserId tenantUserId,
        PersonName? newName,
        MembershipStatus? newStatus,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users
            .Include(candidate => candidate.Memberships)
            .SingleOrDefaultAsync(
                candidate =>
                    candidate.Id == tenantUserId &&
                    candidate.Memberships.Any(membership =>
                        membership.OrganizationId == organizationId &&
                        membership.Role == UserRole.Tenant),
                cancellationToken);

        var membership = user?.Memberships.SingleOrDefault(candidate =>
            candidate.OrganizationId == organizationId &&
            candidate.Role == UserRole.Tenant);

        if (user is null || membership is null)
        {
            return TenantErrors.TenantNotFound;
        }

        if (newName is not null)
        {
            user.Rename(newName);
        }

        if (newStatus.HasValue)
        {
            var statusResult = user.UpdateMembershipStatus(organizationId, newStatus.Value);
            if (statusResult.IsFailure)
            {
                return statusResult.Error;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var activeLeaseCount = await dbContext.Leases
            .AsNoTracking()
            .CountAsync(
                lease =>
                    lease.OrganizationId == organizationId &&
                    lease.TenantId == user.Id &&
                    lease.Status == LeaseStatus.Active,
                cancellationToken);

        return new TenantResponse(
            user.Id,
            user.Name.Value,
            user.Email.Value,
            membership.Status,
            activeLeaseCount,
            membership.CreatedAt);
    }
}
