using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Leasing.Common;
using Rentura.Application.Features.Leasing.GetLeases;

namespace Rentura.Api.Endpoints.Leasing;

internal sealed class GetLeasesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/leases", HandleAsync)
            .RequireAuthorization("Member")
            .WithTags("Leasing")
            .WithName("GetLeases")
            .WithSummary("Listar contratos de alquiler de la organización o del inquilino")
            .Produces<IReadOnlyList<LeaseResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
    }

    private static async Task<IResult> HandleAsync(
        IQueryHandler<GetLeasesQuery, IReadOnlyList<LeaseResponse>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new GetLeasesQuery(), cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
