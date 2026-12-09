using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Rentura.Api.Endpoints.Payments.Requests;
using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Payments.Common;
using Rentura.Application.Features.Payments.CreatePayment;

namespace Rentura.Api.Endpoints.Payments;

internal sealed class CreatePaymentEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/payments", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Payments")
            .WithName("CreatePayment")
            .WithSummary("Registrar un nuevo cargo manual para un contrato vigente")
            .Produces<PaymentResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> HandleAsync(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CreatePaymentRequest? request,
        ICommandHandler<CreatePaymentCommand, PaymentResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new CreatePaymentCommand(
            request?.LeaseId,
            request?.Category,
            request?.Provider,
            request?.PeriodLabel,
            request?.Description,
            request?.Amount,
            request?.DueAt,
            request?.Reference);

        var result = await handler.Handle(command, cancellationToken);

        return result.IsSuccess
            ? Results.Created($"/api/payments/{result.Value.Id}", result.Value)
            : result.ToProblem();
    }
}
