namespace Rentura.Application.Features.Dashboard.GetSummary;

public sealed record DashboardPortfolioResponse(
    int TotalUnits,
    int OccupiedUnits,
    int AvailableUnits,
    int MaintenanceUnits);
