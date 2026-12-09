using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.Common;
using Rentura.Application.Features.Tenants.SuspendTenant;

namespace Rentura.Api.Endpoints.Tenants;

internal sealed class SuspendTenantEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("/tenants/{tenantId:guid}", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Tenants")
            .WithName("SuspendTenant")
            .WithSummary("Suspender la membresía de un inquilino")
            .Produces<TenantResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> HandleAsync(
        Guid tenantId,
        ICommandHandler<SuspendTenantCommand, TenantResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new SuspendTenantCommand(tenantId), cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
