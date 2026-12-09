using Microsoft.AspNetCore.Mvc;
using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.Common;
using Rentura.Application.Features.Properties.ListProperties;

namespace Rentura.Api.Endpoints.Properties;

internal sealed class ListPropertiesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/properties", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Properties")
            .WithName("ListProperties")
            .WithSummary("Listar propiedades de la organización")
            .Produces<IReadOnlyList<PropertyListItemResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
    }

    private static async Task<IResult> HandleAsync(
        [FromQuery] string? includeInactive,
        IQueryHandler<ListPropertiesQuery, IReadOnlyList<PropertyListItemResponse>> handler,
        CancellationToken cancellationToken)
    {
        var query = new ListPropertiesQuery(string.Equals(includeInactive, "true", StringComparison.Ordinal));
        var result = await handler.Handle(query, cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
