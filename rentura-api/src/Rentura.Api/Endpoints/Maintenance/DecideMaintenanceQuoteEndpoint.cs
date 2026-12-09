using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Rentura.Api.Endpoints.Maintenance.Requests;
using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Maintenance.Common;
using Rentura.Application.Features.Maintenance.DecideQuote;

namespace Rentura.Api.Endpoints.Maintenance;

internal sealed class DecideMaintenanceQuoteEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPatch("/maintenance/tickets/quotes/{quoteId:guid}/decision", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Maintenance")
            .WithName("DecideMaintenanceQuote")
            .WithSummary("Aprobar o rechazar un presupuesto de mantenimiento")
            .Produces<MaintenanceQuoteResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> HandleAsync(
        Guid quoteId,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] DecideMaintenanceQuoteRequest? request,
        ICommandHandler<DecideMaintenanceQuoteCommand, MaintenanceQuoteResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new DecideMaintenanceQuoteCommand(quoteId, request?.Decision);
        var result = await handler.Handle(command, cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
