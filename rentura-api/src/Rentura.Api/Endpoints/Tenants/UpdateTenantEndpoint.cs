using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Rentura.Api.Endpoints.Tenants.Requests;
using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.Common;
using Rentura.Application.Features.Tenants.UpdateTenant;

namespace Rentura.Api.Endpoints.Tenants;

internal sealed class UpdateTenantEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPatch("/tenants/{tenantId:guid}", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Tenants")
            .WithName("UpdateTenant")
            .WithSummary("Actualizar nombre o estado de un inquilino")
            .Produces<TenantResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> HandleAsync(
        Guid tenantId,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] UpdateTenantRequest? request,
        ICommandHandler<UpdateTenantCommand, TenantResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new UpdateTenantCommand(tenantId, request?.Name, request?.Status);
        var result = await handler.Handle(command, cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
