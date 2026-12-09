using Rentura.Application.Abstractions.Messaging;

namespace Rentura.Application.Features.Dashboard.GetSummary;

public sealed record GetDashboardSummaryQuery : IQuery<DashboardSummaryResponse>;
