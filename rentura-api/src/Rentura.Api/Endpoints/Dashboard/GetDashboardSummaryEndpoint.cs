using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Dashboard.GetSummary;

namespace Rentura.Api.Endpoints.Dashboard;

internal sealed class GetDashboardSummaryEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/dashboard/summary", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Dashboard")
            .WithName("GetDashboardSummary")
            .WithSummary("Obtener el resumen del panel del propietario")
            .Produces<DashboardSummaryResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
    }

    private static async Task<IResult> HandleAsync(
        IQueryHandler<GetDashboardSummaryQuery, DashboardSummaryResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new GetDashboardSummaryQuery(), cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
