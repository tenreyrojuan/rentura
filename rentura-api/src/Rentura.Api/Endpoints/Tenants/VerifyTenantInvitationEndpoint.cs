using Microsoft.AspNetCore.Mvc;
using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.Common;
using Rentura.Application.Features.Tenants.VerifyTenantInvitation;

namespace Rentura.Api.Endpoints.Tenants;

internal sealed class VerifyTenantInvitationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/tenant-invitations/verify", HandleAsync)
            .AllowAnonymous()
            .WithTags("TenantInvitations")
            .WithName("VerifyTenantInvitation")
            .WithSummary("Verificar si un token de invitación es válido")
            .Produces<TenantInvitationVerificationResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> HandleAsync(
        [FromQuery] string? token,
        IQueryHandler<VerifyTenantInvitationQuery, TenantInvitationVerificationResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new VerifyTenantInvitationQuery(token), cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
