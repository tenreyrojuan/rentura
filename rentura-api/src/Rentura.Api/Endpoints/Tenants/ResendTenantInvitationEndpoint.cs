using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.Common;
using Rentura.Application.Features.Tenants.ResendTenantInvitation;

namespace Rentura.Api.Endpoints.Tenants;

internal sealed class ResendTenantInvitationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/tenants/invitations/{invitationId:guid}/resend", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Tenants")
            .WithName("ResendTenantInvitation")
            .WithSummary("Reenviar una invitación de inquilino pendiente")
            .Produces<TenantInvitationDeliveryResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> HandleAsync(
        Guid invitationId,
        ICommandHandler<ResendTenantInvitationCommand, TenantInvitationDeliveryResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new ResendTenantInvitationCommand(invitationId);
        var result = await handler.Handle(command, cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
