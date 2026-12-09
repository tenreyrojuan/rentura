using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Rentura.Application.Abstractions;

namespace Rentura.Infrastructure.Options;

internal sealed class ClientUrlProvider : IClientUrlProvider
{
    private const string DefaultClientBaseUrl = "http://localhost:5173";

    private readonly ClientOptions _clientOptions;
    private readonly IConfiguration _configuration;

    public ClientUrlProvider(
        IOptions<ClientOptions> clientOptions,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(clientOptions);
        ArgumentNullException.ThrowIfNull(configuration);

        _clientOptions = clientOptions.Value;
        _configuration = configuration;
    }

    public string GetBaseUrl()
    {
        var explicitUrl = _clientOptions.Url;
        if (string.IsNullOrWhiteSpace(explicitUrl))
        {
            explicitUrl = _configuration["ClientUrl"] ?? _configuration["CLIENT_URL"];
        }

        if (!string.IsNullOrWhiteSpace(explicitUrl))
        {
            return explicitUrl.Trim().TrimEnd('/');
        }

        var corsOrigins = _configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
        var firstOrigin = corsOrigins?.FirstOrDefault(origin => !string.IsNullOrWhiteSpace(origin));
        return string.IsNullOrWhiteSpace(firstOrigin)
            ? DefaultClientBaseUrl
            : firstOrigin.Trim().TrimEnd('/');
    }
}
