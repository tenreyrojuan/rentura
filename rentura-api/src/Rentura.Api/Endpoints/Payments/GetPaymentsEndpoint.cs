using Microsoft.AspNetCore.Mvc;
using Rentura.Api.Extensions;
using Rentura.Api.Infrastructure;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Payments.Common;
using Rentura.Application.Features.Payments.GetPayments;
using Rentura.Domain.Payments;
using Rentura.SharedKernel;

namespace Rentura.Api.Endpoints.Payments;

internal sealed class GetPaymentsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/payments", HandleAsync)
            .RequireAuthorization("Member")
            .WithTags("Payments")
            .WithName("GetPayments")
            .WithSummary("Listar cargos y pagos de la organización")
            .Produces<IReadOnlyList<PaymentResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<IResult> HandleAsync(
        [FromQuery] string? status,
        [FromQuery] string? category,
        [FromQuery] string? leaseId,
        IQueryHandler<GetPaymentsQuery, IReadOnlyList<PaymentResponse>> handler,
        CancellationToken cancellationToken)
    {
        PaymentStatus? parsedStatus = null;
        if (status is not null)
        {
            var statusResult = EnumQueryParser.Parse<PaymentStatus>(status, nameof(status));
            if (statusResult.IsFailure)
            {
                return statusResult.ToProblem();
            }

            parsedStatus = statusResult.Value;
        }

        PaymentCategory? parsedCategory = null;
        if (category is not null)
        {
            var categoryResult = EnumQueryParser.Parse<PaymentCategory>(category, nameof(category));
            if (categoryResult.IsFailure)
            {
                return categoryResult.ToProblem();
            }

            parsedCategory = categoryResult.Value;
        }

        Guid? parsedLeaseId = null;
        if (leaseId is not null)
        {
            if (!Guid.TryParse(leaseId, out var guidLeaseId))
            {
                return Result.Failure(PaymentErrors.InvalidLeaseIdQuery).ToProblem();
            }

            parsedLeaseId = guidLeaseId;
        }

        var query = new GetPaymentsQuery(parsedStatus, parsedCategory, parsedLeaseId);
        var result = await handler.Handle(query, cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
