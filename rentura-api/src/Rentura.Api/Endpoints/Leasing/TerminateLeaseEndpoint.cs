using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Leasing.Common;
using Rentura.Application.Features.Leasing.TerminateLease;

namespace Rentura.Api.Endpoints.Leasing;

internal sealed class TerminateLeaseEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("/leases/{leaseId:guid}", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Leasing")
            .WithName("TerminateLease")
            .WithSummary("Finalizar un contrato de alquiler")
            .Produces<LeaseResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> HandleAsync(
        Guid leaseId,
        ICommandHandler<TerminateLeaseCommand, LeaseResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new TerminateLeaseCommand(leaseId), cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
