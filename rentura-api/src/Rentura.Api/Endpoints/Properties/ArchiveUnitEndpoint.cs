using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.ArchiveUnit;
using Rentura.Application.Features.Properties.Common;

namespace Rentura.Api.Endpoints.Properties;

internal sealed class ArchiveUnitEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("/units/{unitId:guid}", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Units")
            .WithName("ArchiveUnit")
            .WithSummary("Archivar una unidad")
            .Produces<UnitListItemResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> HandleAsync(
        Guid unitId,
        ICommandHandler<ArchiveUnitCommand, UnitListItemResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new ArchiveUnitCommand(unitId), cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
