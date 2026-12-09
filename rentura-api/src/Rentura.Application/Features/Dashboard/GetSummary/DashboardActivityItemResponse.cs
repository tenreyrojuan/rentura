namespace Rentura.Application.Features.Dashboard.GetSummary;

public sealed record DashboardActivityItemResponse(
    string Type,
    string Title,
    string Description,
    string Date);
