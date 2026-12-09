using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Payments.CancelPayment;
using Rentura.Application.Features.Payments.Common;

namespace Rentura.Api.Endpoints.Payments;

internal sealed class CancelPaymentEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("/payments/{paymentId:guid}", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Payments")
            .WithName("CancelPayment")
            .WithSummary("Cancelar un cargo pendiente")
            .Produces<PaymentResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> HandleAsync(
        Guid paymentId,
        ICommandHandler<CancelPaymentCommand, PaymentResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new CancelPaymentCommand(paymentId);
        var result = await handler.Handle(command, cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
