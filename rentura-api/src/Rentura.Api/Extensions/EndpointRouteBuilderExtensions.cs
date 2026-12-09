using Rentura.Api.Endpoints;

namespace Rentura.Api.Extensions;

internal static class EndpointRouteBuilderExtensions
{
    public static IEndpointRouteBuilder MapEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var endpoints = app.ServiceProvider.GetServices<IEndpoint>();
        var apiGroup = app.MapGroup("/api");

        foreach (var endpoint in endpoints)
        {
            endpoint.MapEndpoint(apiGroup);
        }

        return app;
    }
}
