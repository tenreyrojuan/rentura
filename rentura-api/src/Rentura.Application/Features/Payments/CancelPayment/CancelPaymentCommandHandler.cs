using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Payments.Common;
using Rentura.Domain.Organizations;
using Rentura.Domain.Payments;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Payments.CancelPayment;

internal sealed class CancelPaymentCommandHandler
    : ICommandHandler<CancelPaymentCommand, PaymentResponse>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    public CancelPaymentCommandHandler(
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

    public async Task<Result<PaymentResponse>> Handle(
        CancelPaymentCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var organizationId = OrganizationId.From(_currentUser.OrganizationId);
        var paymentId = RentalPaymentId.From(command.PaymentId);

        var payment = await _dbContext.RentalPayments
            .SingleOrDefaultAsync(
                candidate => candidate.Id == paymentId && candidate.OrganizationId == organizationId,
                cancellationToken);

        if (payment is null)
        {
            return PaymentErrors.NotFound;
        }

        var cancelResult = payment.Cancel();
        if (cancelResult.IsFailure)
        {
            return cancelResult.Error;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        var view = await PaymentViewQuery.GetByIdAsync(
            _dbContext,
            organizationId,
            payment.Id,
            _timeProvider.GetUtcNow(),
            cancellationToken);

        return view is null
            ? PaymentErrors.NotFound
            : view;
    }
}
