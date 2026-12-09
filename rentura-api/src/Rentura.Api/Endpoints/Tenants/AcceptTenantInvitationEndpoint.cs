using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Rentura.Api.Endpoints.Tenants.Requests;
using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.AcceptTenantInvitation;
using Rentura.Application.Features.Tenants.Common;

namespace Rentura.Api.Endpoints.Tenants;

internal sealed class AcceptTenantInvitationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/tenant-invitations/accept", HandleAsync)
            .AllowAnonymous()
            .RequireRateLimiting("auth")
            .WithTags("TenantInvitations")
            .WithName("AcceptTenantInvitation")
            .WithSummary("Aceptar una invitación de inquilino")
            .Produces<AcceptTenantInvitationResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
    }

    private static async Task<IResult> HandleAsync(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AcceptTenantInvitationRequest? request,
        ICommandHandler<AcceptTenantInvitationCommand, AcceptTenantInvitationResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new AcceptTenantInvitationCommand(request?.Token, request?.Password);
        var result = await handler.Handle(command, cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
