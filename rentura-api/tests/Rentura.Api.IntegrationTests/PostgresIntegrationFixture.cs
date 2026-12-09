using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Rentura.Api.IntegrationTests;

public sealed class PostgresIntegrationFixture : IAsyncLifetime
{
    public PostgresIntegrationFixture()
    {
        Factory = new CustomWebApplicationFactory();
    }

    public CustomWebApplicationFactory Factory { get; }

    public async Task InitializeAsync()
    {
        await Factory.ResetAndSeedDatabaseAsync();
    }

    public async Task DisposeAsync()
    {
        await Factory.DisposeAsync();
    }

    public async Task<string> LoginAndGetAccessTokenAsync(
        HttpClient client,
        string email,
        string password,
        string role)
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email, password, role });

        response.EnsureSuccessStatusCode();

        using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        return doc.RootElement.GetProperty("accessToken").GetString()!;
    }

    public HttpClient CreateAuthorizedClient(string accessToken)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }
}
