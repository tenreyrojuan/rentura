namespace Rentura.Application.Features.Dashboard.GetSummary;

public sealed record DashboardSummaryResponse(
    DashboardStatsResponse Stats,
    DashboardPortfolioResponse Portfolio,
    IReadOnlyList<DashboardPropertyItemResponse> Properties,
    IReadOnlyList<DashboardActivityItemResponse> RecentActivity,
    IReadOnlyList<DashboardIncomeHistoryItemResponse> IncomeHistory);
