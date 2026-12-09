using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Rentura.Api.Endpoints.Payments.Requests;
using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Payments.Common;
using Rentura.Application.Features.Payments.MarkPaymentPaid;

namespace Rentura.Api.Endpoints.Payments;

internal sealed class MarkPaymentPaidEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/payments/{paymentId:guid}/mark-paid", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Payments")
            .WithName("MarkPaymentPaid")
            .WithSummary("Marcar un cargo pendiente como recibido")
            .Produces<PaymentResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> HandleAsync(
        Guid paymentId,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] MarkPaymentPaidRequest? request,
        ICommandHandler<MarkPaymentPaidCommand, PaymentResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new MarkPaymentPaidCommand(paymentId, request?.Reference);
        var result = await handler.Handle(command, cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
