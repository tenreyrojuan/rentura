using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Leasing.Common;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Leasing.TerminateLease;

internal sealed class TerminateLeaseCommandHandler : ICommandHandler<TerminateLeaseCommand, LeaseResponse>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public TerminateLeaseCommandHandler(RenturaDbContext dbContext, ICurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(currentUser);

        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<Result<LeaseResponse>> Handle(
        TerminateLeaseCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var ownerCheck = LeasePersistenceHelper.EnsureOwner(_currentUser);
        if (ownerCheck.IsFailure)
        {
            return ownerCheck.Error;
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

        var terminateResult = await LeasePersistenceHelper.TerminateLeaseAsync(
            _dbContext,
            organizationId,
            lease,
            cancellationToken);

        if (terminateResult.IsFailure)
        {
            return terminateResult.Error;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return await LeasePersistenceHelper.GetLeaseResponseAsync(
            _dbContext,
            organizationId,
            lease.Id,
            cancellationToken);
    }
}
