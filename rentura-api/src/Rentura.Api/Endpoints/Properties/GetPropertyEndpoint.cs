using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.Common;
using Rentura.Application.Features.Properties.GetProperty;

namespace Rentura.Api.Endpoints.Properties;

internal sealed class GetPropertyEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/properties/{propertyId:guid}", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Properties")
            .WithName("GetProperty")
            .WithSummary("Obtener detalle de una propiedad")
            .Produces<PropertyListItemResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> HandleAsync(
        Guid propertyId,
        IQueryHandler<GetPropertyQuery, PropertyListItemResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new GetPropertyQuery(propertyId), cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
