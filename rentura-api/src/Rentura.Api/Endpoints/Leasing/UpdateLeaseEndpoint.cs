using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Rentura.Api.Endpoints.Leasing.Requests;
using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Leasing.Common;
using Rentura.Application.Features.Leasing.UpdateLease;

namespace Rentura.Api.Endpoints.Leasing;

internal sealed class UpdateLeaseEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPatch("/leases/{leaseId:guid}", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Leasing")
            .WithName("UpdateLease")
            .WithSummary("Actualizar términos o estado de un contrato de alquiler")
            .Produces<LeaseResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> HandleAsync(
        Guid leaseId,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] UpdateLeaseRequest? request,
        ICommandHandler<UpdateLeaseCommand, LeaseResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new UpdateLeaseCommand(
            leaseId,
            request?.StartsAt,
            request?.EndsAt,
            request?.MonthlyRent,
            request?.Deposit,
            request?.Currency,
            request?.DueDay,
            request?.AdjustmentIndex,
            request?.AdjustmentFrequencyMonths,
            request?.RoundingRule,
            request?.Status);

        var result = await handler.Handle(command, cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
