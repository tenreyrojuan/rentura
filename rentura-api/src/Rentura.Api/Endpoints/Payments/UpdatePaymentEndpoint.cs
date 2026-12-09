using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Rentura.Api.Endpoints.Payments.Requests;
using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Payments.Common;
using Rentura.Application.Features.Payments.UpdatePayment;

namespace Rentura.Api.Endpoints.Payments;

internal sealed class UpdatePaymentEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPatch("/payments/{paymentId:guid}", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Payments")
            .WithName("UpdatePayment")
            .WithSummary("Actualizar los detalles de un cargo pendiente")
            .Produces<PaymentResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> HandleAsync(
        Guid paymentId,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] UpdatePaymentRequest? request,
        ICommandHandler<UpdatePaymentCommand, PaymentResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new UpdatePaymentCommand(
            paymentId,
            request?.Description,
            request?.Amount,
            request?.DueAt,
            request?.Reference);

        var result = await handler.Handle(command, cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
