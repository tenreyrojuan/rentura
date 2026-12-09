using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Rentura.Api.Endpoints.Properties.Requests;
using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.Common;
using Rentura.Application.Features.Properties.CreateProperty;

namespace Rentura.Api.Endpoints.Properties;

internal sealed class CreatePropertyEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/properties", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Properties")
            .WithName("CreateProperty")
            .WithSummary("Crear una nueva propiedad")
            .Produces<PropertyListItemResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
    }

    private static async Task<IResult> HandleAsync(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CreatePropertyRequest? request,
        ICommandHandler<CreatePropertyCommand, PropertyListItemResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new CreatePropertyCommand(request?.Name, request?.Address, request?.City);
        var result = await handler.Handle(command, cancellationToken);

        return result.IsSuccess
            ? Results.Created($"/api/properties/{result.Value.Id}", result.Value)
            : result.ToProblem();
    }
}
