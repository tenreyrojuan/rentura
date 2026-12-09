using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Rentura.Api.Endpoints.Properties.Requests;
using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.Common;
using Rentura.Application.Features.Properties.UpdateUnit;

namespace Rentura.Api.Endpoints.Properties;

internal sealed class UpdateUnitEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPatch("/units/{unitId:guid}", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Units")
            .WithName("UpdateUnit")
            .WithSummary("Actualizar una unidad")
            .Produces<UnitListItemResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> HandleAsync(
        Guid unitId,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] UpdateUnitRequest? request,
        ICommandHandler<UpdateUnitCommand, UnitListItemResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new UpdateUnitCommand(
            unitId,
            request?.Number,
            request?.MonthlyRent,
            request?.Status);

        var result = await handler.Handle(command, cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
