using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.ArchiveProperty;
using Rentura.Application.Features.Properties.Common;

namespace Rentura.Api.Endpoints.Properties;

internal sealed class ArchivePropertyEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("/properties/{propertyId:guid}", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Properties")
            .WithName("ArchiveProperty")
            .WithSummary("Archivar una propiedad")
            .Produces<PropertyListItemResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> HandleAsync(
        Guid propertyId,
        ICommandHandler<ArchivePropertyCommand, PropertyListItemResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new ArchivePropertyCommand(propertyId), cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
