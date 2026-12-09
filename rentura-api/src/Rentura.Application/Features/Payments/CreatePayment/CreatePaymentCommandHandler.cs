using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Payments.Common;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.Domain.Payments;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Payments.CreatePayment;

internal sealed class CreatePaymentCommandHandler
    : ICommandHandler<CreatePaymentCommand, PaymentResponse>
{
    private const string PostgresUniqueViolationSqlState = "23505";

    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    public CreatePaymentCommandHandler(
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
        CreatePaymentCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var normalizedPeriod = command.PeriodLabel?.Trim();
        if (string.IsNullOrWhiteSpace(command.LeaseId) ||
            string.IsNullOrWhiteSpace(normalizedPeriod) ||
            normalizedPeriod.Length > RentalPayment.MaxPeriodLabelLength)
        {
            return RentalPaymentErrors.InvalidPeriodLabel;
        }

        var category = PaymentCategory.Rent;
        if (command.Category is not null &&
            !PaymentInputParser.TryParseCategory(command.Category, out category))
        {
            return RentalPaymentErrors.InvalidCategory;
        }

        var normalizedProvider = command.Provider?.Trim() ?? string.Empty;
        if (category == PaymentCategory.Utility && string.IsNullOrEmpty(normalizedProvider))
        {
            return RentalPaymentErrors.MissingUtilityProvider;
        }

        if (normalizedProvider.Length > RentalPayment.MaxProviderLength)
        {
            return RentalPaymentErrors.ProviderTooLong;
        }

        if (!Guid.TryParse(command.LeaseId.Trim(), out var rawLeaseGuid))
        {
            return PaymentErrors.ActiveLeaseNotFound;
        }

        var organizationId = OrganizationId.From(_currentUser.OrganizationId);
        var leaseId = LeaseId.From(rawLeaseGuid);

        var leaseInfo = await _dbContext.Leases
            .AsNoTracking()
            .Where(lease =>
                lease.Id == leaseId &&
                lease.OrganizationId == organizationId &&
                lease.Status == LeaseStatus.Active)
            .Select(lease => new
            {
                lease.Id,
                MonthlyRentAmount = lease.MonthlyRent.Amount,
                MonthlyRentCurrency = lease.MonthlyRent.Currency,
                lease.DueDay,
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (leaseInfo is null)
        {
            return PaymentErrors.ActiveLeaseNotFound;
        }

        var effectiveAmountValue = !command.Amount.HasValue && category == PaymentCategory.Rent
            ? leaseInfo.MonthlyRentAmount
            : command.Amount;

        if (!effectiveAmountValue.HasValue || effectiveAmountValue.Value <= 0m)
        {
            return RentalPaymentErrors.InvalidAmount;
        }

        if (!string.IsNullOrWhiteSpace(command.Description) &&
            command.Description.Trim().Length > RentalPayment.MaxDescriptionLength)
        {
            return RentalPaymentErrors.DescriptionTooLong;
        }

        if (!string.IsNullOrWhiteSpace(command.Reference) &&
            command.Reference.Trim().Length > RentalPayment.MaxReferenceLength)
        {
            return RentalPaymentErrors.ReferenceTooLong;
        }

        DateTimeOffset dueAt;
        if (category == PaymentCategory.Rent)
        {
            var dueDateResult = RentalPayment.ResolveRentDueDate(normalizedPeriod, leaseInfo.DueDay);
            if (dueDateResult.IsFailure)
            {
                return dueDateResult.Error;
            }

            dueAt = dueDateResult.Value;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(command.DueAt))
            {
                return PaymentErrors.MissingDueDate;
            }

            if (!PaymentInputParser.TryParseUtcDate(command.DueAt, out dueAt))
            {
                return PaymentErrors.InvalidDueDate;
            }
        }

        var moneyResult = Money.Create(effectiveAmountValue.Value, leaseInfo.MonthlyRentCurrency);
        if (moneyResult.IsFailure)
        {
            return moneyResult.Error;
        }

        var duplicateExists = await _dbContext.RentalPayments
            .AsNoTracking()
            .AnyAsync(
                payment => payment.OrganizationId == organizationId &&
                           payment.LeaseId == leaseInfo.Id &&
                           payment.Category == category &&
                           payment.PeriodLabel == normalizedPeriod &&
                           payment.Provider == normalizedProvider,
                cancellationToken);

        if (duplicateExists)
        {
            return PaymentErrors.DuplicateCharge;
        }

        var paymentResult = RentalPayment.Create(
            organizationId,
            leaseInfo.Id,
            UserId.From(_currentUser.UserId),
            category,
            normalizedProvider,
            normalizedPeriod,
            moneyResult.Value,
            dueAt,
            command.Description,
            command.Reference);

        if (paymentResult.IsFailure)
        {
            return paymentResult.Error;
        }

        var payment = paymentResult.Value;
        _dbContext.RentalPayments.Add(payment);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            return PaymentErrors.DuplicateCharge;
        }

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

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is DbException dbException &&
        string.Equals(dbException.SqlState, PostgresUniqueViolationSqlState, StringComparison.Ordinal);
}
