using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Rentura.Api.Endpoints.Maintenance.Requests;
using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Maintenance.AddQuote;
using Rentura.Application.Features.Maintenance.Common;

namespace Rentura.Api.Endpoints.Maintenance;

internal sealed class AddMaintenanceQuoteEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/maintenance/tickets/{ticketId:guid}/quotes", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Maintenance")
            .WithName("AddMaintenanceQuote")
            .WithSummary("Agregar un presupuesto a un ticket de mantenimiento")
            .Produces<MaintenanceQuoteResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> HandleAsync(
        Guid ticketId,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AddMaintenanceQuoteRequest? request,
        ICommandHandler<AddMaintenanceQuoteCommand, MaintenanceQuoteResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new AddMaintenanceQuoteCommand(
            ticketId,
            request?.Vendor,
            request?.Amount,
            request?.Notes);

        var result = await handler.Handle(command, cancellationToken);

        return result.IsSuccess
            ? Results.Created($"/api/maintenance/tickets/{ticketId}/quotes/{result.Value.Id}", result.Value)
            : result.ToProblem();
    }
}
