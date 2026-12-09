using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Payments.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Payments.GetPayments;

internal sealed class GetPaymentsQueryHandler
    : IQueryHandler<GetPaymentsQuery, IReadOnlyList<PaymentResponse>>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    public GetPaymentsQueryHandler(
        RenturaDbContext dbContext,
        ICurrentUser currentUser,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(currentUser);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _dbContext = dbContext;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public async Task<Result<IReadOnlyList<PaymentResponse>>> Handle(
        GetPaymentsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var organizationId = OrganizationId.From(_currentUser.OrganizationId);
        UserId? tenantFilter = _currentUser.Role == UserRole.Owner
            ? null
            : UserId.From(_currentUser.UserId);
        LeaseId? leaseFilter = query.LeaseId.HasValue
            ? LeaseId.From(query.LeaseId.Value)
            : null;

        var payments = await PaymentViewQuery.ListAsync(
            _dbContext,
            organizationId,
            tenantFilter,
            query.Status,
            query.Category,
            leaseFilter,
            _timeProvider.GetUtcNow(),
            cancellationToken);

        return Result.Success(payments);
    }
}
