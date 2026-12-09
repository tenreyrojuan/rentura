using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Payments.Common;
using Rentura.Domain.Common;
using Rentura.Domain.Organizations;
using Rentura.Domain.Payments;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Payments.UpdatePayment;

internal sealed class UpdatePaymentCommandHandler
    : ICommandHandler<UpdatePaymentCommand, PaymentResponse>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    public UpdatePaymentCommandHandler(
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
        UpdatePaymentCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (command.Description is null &&
            command.Amount is null &&
            command.DueAt is null &&
            command.Reference is null)
        {
            return PaymentErrors.NoFieldsToUpdate;
        }

        if (command.Description is not null &&
            command.Description.Trim().Length > RentalPayment.MaxDescriptionLength)
        {
            return RentalPaymentErrors.DescriptionTooLong;
        }

        if (command.Reference is not null &&
            command.Reference.Trim().Length > RentalPayment.MaxReferenceLength)
        {
            return RentalPaymentErrors.ReferenceTooLong;
        }

        if (command.Amount.HasValue && command.Amount.Value <= 0m)
        {
            return RentalPaymentErrors.InvalidAmount;
        }

        DateTimeOffset? parsedDueAt = null;
        if (command.DueAt is not null)
        {
            if (!PaymentInputParser.TryParseUtcDate(command.DueAt, out var dueAt))
            {
                return PaymentErrors.InvalidDueDate;
            }

            parsedDueAt = dueAt;
        }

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

        int? leaseDueDay = null;
        if (parsedDueAt.HasValue && payment.Category == PaymentCategory.Rent)
        {
            leaseDueDay = await _dbContext.Leases
                .AsNoTracking()
                .Where(lease => lease.Id == payment.LeaseId && lease.OrganizationId == organizationId)
                .Select(lease => (int?)lease.DueDay)
                .SingleOrDefaultAsync(cancellationToken);
        }

        Money updatedAmount = payment.Amount;
        if (command.Amount.HasValue)
        {
            var moneyResult = Money.Create(command.Amount.Value, payment.Amount.Currency);
            if (moneyResult.IsFailure)
            {
                return moneyResult.Error;
            }

            updatedAmount = moneyResult.Value;
        }

        var updateResult = payment.UpdateDetails(
            updatedAmount,
            parsedDueAt ?? payment.DueAt,
            command.Description is not null ? command.Description : payment.Description,
            command.Reference is not null ? command.Reference : payment.Reference,
            leaseDueDay);

        if (updateResult.IsFailure)
        {
            return updateResult.Error;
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
