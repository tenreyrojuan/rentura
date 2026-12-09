using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Maintenance.Common;
using Rentura.Application.Features.Maintenance.GetTickets;

namespace Rentura.Api.Endpoints.Maintenance;

internal sealed class GetMaintenanceTicketsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/maintenance/tickets", HandleAsync)
            .RequireAuthorization("Member")
            .WithTags("Maintenance")
            .WithName("ListMaintenanceTickets")
            .WithSummary("Listar tickets de mantenimiento y unidades habilitadas")
            .Produces<MaintenanceTicketsResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<IResult> HandleAsync(
        IQueryHandler<GetMaintenanceTicketsQuery, MaintenanceTicketsResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new GetMaintenanceTicketsQuery(), cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
