using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Rentura.Api.Endpoints.Maintenance.Requests;
using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Maintenance.Common;
using Rentura.Application.Features.Maintenance.UpdateTicketStatus;

namespace Rentura.Api.Endpoints.Maintenance;

internal sealed class UpdateMaintenanceTicketStatusEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPatch("/maintenance/tickets/{ticketId:guid}/status", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Maintenance")
            .WithName("UpdateMaintenanceTicketStatus")
            .WithSummary("Actualizar el estado de un ticket de mantenimiento")
            .Produces<MaintenanceTicketResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> HandleAsync(
        Guid ticketId,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] UpdateMaintenanceTicketStatusRequest? request,
        ICommandHandler<UpdateMaintenanceTicketStatusCommand, MaintenanceTicketResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new UpdateMaintenanceTicketStatusCommand(ticketId, request?.Status);
        var result = await handler.Handle(command, cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
