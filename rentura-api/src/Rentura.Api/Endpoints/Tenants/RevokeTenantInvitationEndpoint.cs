using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.Common;
using Rentura.Application.Features.Tenants.RevokeTenantInvitation;

namespace Rentura.Api.Endpoints.Tenants;

internal sealed class RevokeTenantInvitationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("/tenants/invitations/{invitationId:guid}", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Tenants")
            .WithName("RevokeTenantInvitation")
            .WithSummary("Revocar una invitación de inquilino pendiente")
            .Produces<RevokeTenantInvitationResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> HandleAsync(
        Guid invitationId,
        ICommandHandler<RevokeTenantInvitationCommand, RevokeTenantInvitationResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(
            new RevokeTenantInvitationCommand(invitationId),
            cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
