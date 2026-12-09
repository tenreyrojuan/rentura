namespace Rentura.Application.Features.Dashboard.GetSummary;

public sealed record DashboardPropertyItemResponse(
    Guid Id,
    string Name,
    string Address,
    int Units,
    int Occupancy);
