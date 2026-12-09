namespace Rentura.Application.Features.Dashboard.GetSummary;

public sealed record DashboardStatsResponse(
    decimal MonthlyIncome,
    int Occupancy,
    int PendingPayments,
    int OpenTickets);
