using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Rentura.Api.Endpoints.Tenants.Requests;
using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.Common;
using Rentura.Application.Features.Tenants.InviteTenant;

namespace Rentura.Api.Endpoints.Tenants;

internal sealed class InviteTenantEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/tenants/invitations", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Tenants")
            .WithName("InviteTenant")
            .WithSummary("Crear y enviar una invitación de inquilino")
            .Produces<TenantInvitationDeliveryResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> HandleAsync(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] InviteTenantRequest? request,
        ICommandHandler<InviteTenantCommand, TenantInvitationDeliveryResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new InviteTenantCommand(request?.Name, request?.Email);
        var result = await handler.Handle(command, cancellationToken);

        return result.IsSuccess
            ? Results.Created($"/api/tenants/invitations/{result.Value.Invitation.Id}", result.Value)
            : result.ToProblem();
    }
}
