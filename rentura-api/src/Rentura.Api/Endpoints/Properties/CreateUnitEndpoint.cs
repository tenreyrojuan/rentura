using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Rentura.Api.Endpoints.Properties.Requests;
using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.Common;
using Rentura.Application.Features.Properties.CreateUnit;

namespace Rentura.Api.Endpoints.Properties;

internal sealed class CreateUnitEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/properties/{propertyId:guid}/units", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Units")
            .WithName("CreateUnit")
            .WithSummary("Crear una nueva unidad en una propiedad")
            .Produces<UnitListItemResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> HandleAsync(
        Guid propertyId,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CreateUnitRequest? request,
        ICommandHandler<CreateUnitCommand, UnitListItemResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new CreateUnitCommand(propertyId, request?.Number, request?.MonthlyRent);
        var result = await handler.Handle(command, cancellationToken);

        return result.IsSuccess
            ? Results.Created($"/api/properties/{propertyId}/units/{result.Value.Id}", result.Value)
            : result.ToProblem();
    }
}
