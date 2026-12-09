using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Rentura.Api.Endpoints.Leasing.Requests;
using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Leasing.Common;
using Rentura.Application.Features.Leasing.CreateLease;

namespace Rentura.Api.Endpoints.Leasing;

internal sealed class CreateLeaseEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/leases", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Leasing")
            .WithName("CreateLease")
            .WithSummary("Crear un nuevo contrato de alquiler")
            .Produces<LeaseResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> HandleAsync(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CreateLeaseRequest? request,
        ICommandHandler<CreateLeaseCommand, LeaseResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new CreateLeaseCommand(
            request?.UnitId,
            request?.TenantId,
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
            ? Results.Created($"/api/leases/{result.Value.Id}", result.Value)
            : result.ToProblem();
    }
}
