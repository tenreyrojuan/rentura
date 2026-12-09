using Rentura.Application.Abstractions;

namespace Rentura.Application.UnitTests.Tenants.Fakes;

internal sealed class FakeClientUrlProvider : IClientUrlProvider
{
    private readonly string _baseUrl;

    public FakeClientUrlProvider(string baseUrl = "http://localhost:5173")
    {
        _baseUrl = baseUrl;
    }

    public string GetBaseUrl() => _baseUrl;
}
