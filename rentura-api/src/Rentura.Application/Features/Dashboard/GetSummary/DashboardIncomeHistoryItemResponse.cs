namespace Rentura.Application.Features.Dashboard.GetSummary;

public sealed record DashboardIncomeHistoryItemResponse(
    string Month,
    decimal Amount);
