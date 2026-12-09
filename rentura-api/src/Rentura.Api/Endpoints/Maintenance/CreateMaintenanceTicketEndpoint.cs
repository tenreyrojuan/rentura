using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Rentura.Api.Endpoints.Maintenance.Requests;
using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Maintenance.Common;
using Rentura.Application.Features.Maintenance.CreateTicket;

namespace Rentura.Api.Endpoints.Maintenance;

internal sealed class CreateMaintenanceTicketEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/maintenance/tickets", HandleAsync)
            .RequireAuthorization("Member")
            .WithTags("Maintenance")
            .WithName("CreateMaintenanceTicket")
            .WithSummary("Crear un ticket de mantenimiento")
            .Produces<MaintenanceTicketResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
    }

    private static async Task<IResult> HandleAsync(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CreateMaintenanceTicketRequest? request,
        ICommandHandler<CreateMaintenanceTicketCommand, MaintenanceTicketResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new CreateMaintenanceTicketCommand(
            request?.UnitId,
            request?.Title,
            request?.Description,
            request?.Category,
            request?.Priority);

        var result = await handler.Handle(command, cancellationToken);

        return result.IsSuccess
            ? Results.Created($"/api/maintenance/tickets/{result.Value.Id}", result.Value)
            : result.ToProblem();
    }
}
