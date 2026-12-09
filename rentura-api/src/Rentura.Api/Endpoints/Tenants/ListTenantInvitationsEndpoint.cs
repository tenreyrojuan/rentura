using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.Common;
using Rentura.Application.Features.Tenants.ListTenantInvitations;

namespace Rentura.Api.Endpoints.Tenants;

internal sealed class ListTenantInvitationsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/tenants/invitations", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Tenants")
            .WithName("ListTenantInvitations")
            .WithSummary("Listar las invitaciones de inquilinos de la organización")
            .Produces<IReadOnlyList<TenantInvitationResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
    }

    private static async Task<IResult> HandleAsync(
        IQueryHandler<ListTenantInvitationsQuery, IReadOnlyList<TenantInvitationResponse>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new ListTenantInvitationsQuery(), cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
