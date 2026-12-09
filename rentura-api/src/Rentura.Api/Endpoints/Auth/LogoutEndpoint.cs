using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Rentura.Api.Endpoints.Auth.Requests;
using Rentura.Api.Extensions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Auth.Common;
using Rentura.Application.Features.Auth.Logout;

namespace Rentura.Api.Endpoints.Auth;

internal sealed class LogoutEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/auth/logout", HandleAsync)
            .AllowAnonymous()
            .WithTags("Auth")
            .WithName("Logout")
            .WithSummary("Cerrar sesión revocando el refresh token")
            .Produces<LogoutResponse>(StatusCodes.Status200OK);
    }

    private static async Task<IResult> HandleAsync(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LogoutRequest? request,
        ICommandHandler<LogoutCommand, LogoutResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new LogoutCommand(request?.RefreshToken);
        var result = await handler.Handle(command, cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.ToProblem();
    }
}
