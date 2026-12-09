using Microsoft.AspNetCore.Mvc;
using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.Common;
using Rentura.Application.Features.Properties.ListUnits;

namespace Rentura.Api.Endpoints.Properties;

internal sealed class ListUnitsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/properties/{propertyId:guid}/units", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Units")
            .WithName("ListUnits")
            .WithSummary("Listar unidades de una propiedad")
            .Produces<IReadOnlyList<UnitListItemResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> HandleAsync(
        Guid propertyId,
        [FromQuery] string? includeInactive,
        IQueryHandler<ListUnitsQuery, IReadOnlyList<UnitListItemResponse>> handler,
        CancellationToken cancellationToken)
    {
        var query = new ListUnitsQuery(
            propertyId,
            string.Equals(includeInactive, "true", StringComparison.Ordinal));
        var result = await handler.Handle(query, cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
