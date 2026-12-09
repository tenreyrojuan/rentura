using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Rentura.Api.Endpoints.Properties.Requests;
using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.Common;
using Rentura.Application.Features.Properties.UpdateProperty;

namespace Rentura.Api.Endpoints.Properties;

internal sealed class UpdatePropertyEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPatch("/properties/{propertyId:guid}", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Properties")
            .WithName("UpdateProperty")
            .WithSummary("Actualizar una propiedad")
            .Produces<PropertyListItemResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> HandleAsync(
        Guid propertyId,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] UpdatePropertyRequest? request,
        ICommandHandler<UpdatePropertyCommand, PropertyListItemResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new UpdatePropertyCommand(
            propertyId,
            request?.Name,
            request?.Address,
            request?.City,
            request?.Status);

        var result = await handler.Handle(command, cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
