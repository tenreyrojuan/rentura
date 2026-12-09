using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Domain.Maintenance;
using Rentura.Domain.Organizations;
using Rentura.Domain.Payments;
using Rentura.Domain.Properties;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Dashboard.GetSummary;

internal sealed class GetDashboardSummaryQueryHandler
    : IQueryHandler<GetDashboardSummaryQuery, DashboardSummaryResponse>
{
    private const int IncomeHistoryMonths = 6;

    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    public GetDashboardSummaryQueryHandler(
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

    public async Task<Result<DashboardSummaryResponse>> Handle(
        GetDashboardSummaryQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!_currentUser.IsAuthenticated || _currentUser.OrganizationId == Guid.Empty)
        {
            return Error.Unauthorized("Dashboard.Unauthorized", "Inicia sesión para continuar.");
        }

        var organizationId = OrganizationId.From(_currentUser.OrganizationId);
        var utcNow = _timeProvider.GetUtcNow().ToUniversalTime();
        var currentMonthStart = new DateTimeOffset(utcNow.Year, utcNow.Month, 1, 0, 0, 0, TimeSpan.Zero);
        var historyStart = currentMonthStart.AddMonths(-(IncomeHistoryMonths - 1));
        var nextMonthStart = currentMonthStart.AddMonths(1);

        var activeProperties = await _dbContext.Properties
            .AsNoTracking()
            .Where(property =>
                property.OrganizationId == organizationId &&
                property.Status == PropertyStatus.Active)
            .OrderByDescending(property => property.CreatedAt)
            .Select(property => new
            {
                property.Id,
                property.Name,
                property.Address,
                UnitStatuses = property.Units
                    .Where(unit => unit.Status != UnitStatus.Inactive)
                    .Select(unit => unit.Status)
                    .ToList(),
            })
            .ToListAsync(cancellationToken);

        var openTickets = await _dbContext.MaintenanceTickets
            .AsNoTracking()
            .CountAsync(
                ticket =>
                    ticket.OrganizationId == organizationId &&
                    (ticket.Status == TicketStatus.Open ||
                     ticket.Status == TicketStatus.InProgress ||
                     ticket.Status == TicketStatus.WaitingQuote),
                cancellationToken);

        var pendingPayments = await _dbContext.RentalPayments
            .AsNoTracking()
            .CountAsync(
                payment =>
                    payment.OrganizationId == organizationId &&
                    payment.Status == PaymentStatus.Pending,
                cancellationToken);

        var paidPayments = await _dbContext.RentalPayments
            .AsNoTracking()
            .Where(payment =>
                payment.OrganizationId == organizationId &&
                payment.Status == PaymentStatus.Paid &&
                payment.PaidAt != null &&
                payment.PaidAt >= historyStart &&
                payment.PaidAt < nextMonthStart)
            .Select(payment => new
            {
                payment.Amount,
                PaidAt = payment.PaidAt!.Value,
            })
            .ToListAsync(cancellationToken);

        var totalUnits = 0;
        var occupiedUnits = 0;
        var availableUnits = 0;
        var maintenanceUnits = 0;

        var propertyItems = new List<DashboardPropertyItemResponse>(activeProperties.Count);

        foreach (var property in activeProperties)
        {
            var propertyTotal = property.UnitStatuses.Count;
            var propertyOccupied = 0;

            foreach (var status in property.UnitStatuses)
            {
                totalUnits++;
                switch (status)
                {
                    case UnitStatus.Occupied:
                        occupiedUnits++;
                        propertyOccupied++;
                        break;
                    case UnitStatus.Available:
                        availableUnits++;
                        break;
                    case UnitStatus.Maintenance:
                        maintenanceUnits++;
                        break;
                }
            }

            propertyItems.Add(new DashboardPropertyItemResponse(
                property.Id.Value,
                property.Name,
                property.Address.ToString(),
                propertyTotal,
                CalculateOccupancy(propertyOccupied, propertyTotal)));
        }

        var orderedMonths = new List<string>(IncomeHistoryMonths);
        var monthlyTotals = new Dictionary<string, decimal>(IncomeHistoryMonths, StringComparer.Ordinal);

        for (var offset = 0; offset < IncomeHistoryMonths; offset++)
        {
            var monthKey = historyStart.AddMonths(offset).ToString("yyyy-MM", CultureInfo.InvariantCulture);
            orderedMonths.Add(monthKey);
            monthlyTotals[monthKey] = 0m;
        }

        foreach (var payment in paidPayments)
        {
            var monthKey = payment.PaidAt.ToUniversalTime().ToString("yyyy-MM", CultureInfo.InvariantCulture);
            if (monthlyTotals.TryGetValue(monthKey, out var currentAmount))
            {
                monthlyTotals[monthKey] = currentAmount + payment.Amount.Amount;
            }
        }

        var currentMonthKey = currentMonthStart.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        var monthlyIncome = monthlyTotals[currentMonthKey];

        var incomeHistory = orderedMonths
            .Select(month => new DashboardIncomeHistoryItemResponse(month, monthlyTotals[month]))
            .ToArray();

        return new DashboardSummaryResponse(
            new DashboardStatsResponse(
                monthlyIncome,
                CalculateOccupancy(occupiedUnits, totalUnits),
                pendingPayments,
                openTickets),
            new DashboardPortfolioResponse(
                totalUnits,
                occupiedUnits,
                availableUnits,
                maintenanceUnits),
            propertyItems,
            Array.Empty<DashboardActivityItemResponse>(),
            incomeHistory);
    }

    private static int CalculateOccupancy(int occupiedUnits, int totalUnits) =>
        totalUnits > 0
            ? (int)Math.Round((decimal)occupiedUnits / totalUnits * 100m, 0, MidpointRounding.AwayFromZero)
            : 0;
}
