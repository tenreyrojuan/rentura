using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Tenants.Common;
using Rentura.Application.Features.Tenants.ListTenants;

namespace Rentura.Api.Endpoints.Tenants;

internal sealed class ListTenantsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/tenants", HandleAsync)
            .RequireAuthorization("Owner")
            .WithTags("Tenants")
            .WithName("ListTenants")
            .WithSummary("Listar los inquilinos de la organización")
            .Produces<IReadOnlyList<TenantResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
    }

    private static async Task<IResult> HandleAsync(
        IQueryHandler<ListTenantsQuery, IReadOnlyList<TenantResponse>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new ListTenantsQuery(), cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
