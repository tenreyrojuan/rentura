using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Rentura.Api.IntegrationTests;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class AuthorizationAndRateLimitIntegrationTests
{
    private readonly PostgresIntegrationFixture _fixture;

    public AuthorizationAndRateLimitIntegrationTests(PostgresIntegrationFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    [Fact]
    public async Task GetProperties_WithoutToken_ShouldReturn401WithSpanishMessage()
    {
        using var client = _fixture.Factory.CreateClient();

        var response = await client.GetAsync("/api/properties");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        using var payload = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal(
            "Inicia sesión para continuar.",
            payload.RootElement.GetProperty("message").GetString());
    }

    [Fact]
    public async Task GetProperties_WithTenantToken_ShouldReturn403WithSpanishMessage()
    {
        using var anonClient = _fixture.Factory.CreateClient();
        var tenantToken = await _fixture.LoginAndGetAccessTokenAsync(
            anonClient,
            "inquilino@rentura.local",
            "Rentura-Tenant-2026!",
            "TENANT");

        using var tenantClient = _fixture.CreateAuthorizedClient(tenantToken);
        var response = await tenantClient.GetAsync("/api/properties");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        using var payload = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal(
            "No tienes permisos para acceder a este recurso.",
            payload.RootElement.GetProperty("message").GetString());
    }

    [Fact]
    public async Task CoreReadEndpoints_WithOwnerToken_ShouldReturn200WithUpperSnakeCaseEnums()
    {
        using var anonClient = _fixture.Factory.CreateClient();
        var ownerToken = await _fixture.LoginAndGetAccessTokenAsync(
            anonClient,
            "propietario@rentura.local",
            "Rentura-Owner-2026!",
            "OWNER");

        using var client = _fixture.CreateAuthorizedClient(ownerToken);

        var propertiesResponse = await client.GetAsync("/api/properties");
        Assert.Equal(HttpStatusCode.OK, propertiesResponse.StatusCode);
        using (var doc = await JsonDocument.ParseAsync(await propertiesResponse.Content.ReadAsStreamAsync()))
        {
            var demoProperty = doc.RootElement
                .EnumerateArray()
                .Single(item => item.GetProperty("name").GetString() == "Edificio Demo");
            Assert.Equal("ACTIVE", demoProperty.GetProperty("status").GetString());
        }

        var leasesResponse = await client.GetAsync("/api/leases");
        Assert.Equal(HttpStatusCode.OK, leasesResponse.StatusCode);
        using (var doc = await JsonDocument.ParseAsync(await leasesResponse.Content.ReadAsStreamAsync()))
        {
            var first = doc.RootElement[0];
            Assert.Equal("ACTIVE", first.GetProperty("status").GetString());
            Assert.Equal("NONE", first.GetProperty("adjustmentIndex").GetString());
            Assert.Equal("NONE", first.GetProperty("roundingRule").GetString());
        }

        var paymentsResponse = await client.GetAsync("/api/payments");
        Assert.Equal(HttpStatusCode.OK, paymentsResponse.StatusCode);
        using (var doc = await JsonDocument.ParseAsync(await paymentsResponse.Content.ReadAsStreamAsync()))
        {
            var first = doc.RootElement[0];
            Assert.Equal("RENT", first.GetProperty("category").GetString());
            Assert.Equal("PENDING", first.GetProperty("status").GetString());
        }

        var ticketsResponse = await client.GetAsync("/api/maintenance/tickets");
        Assert.Equal(HttpStatusCode.OK, ticketsResponse.StatusCode);
        using (var doc = await JsonDocument.ParseAsync(await ticketsResponse.Content.ReadAsStreamAsync()))
        {
            var demoTicket = doc.RootElement
                .GetProperty("tickets")
                .EnumerateArray()
                .Single(item => item.GetProperty("title").GetString() == "Revisar calefón de unidad 2A");
            Assert.Equal("GAS", demoTicket.GetProperty("category").GetString());
            Assert.Equal("NORMAL", demoTicket.GetProperty("priority").GetString());
            Assert.Equal("OPEN", demoTicket.GetProperty("status").GetString());
        }

        var summaryResponse = await client.GetAsync("/api/dashboard/summary");
        Assert.Equal(HttpStatusCode.OK, summaryResponse.StatusCode);
        using (var doc = await JsonDocument.ParseAsync(await summaryResponse.Content.ReadAsStreamAsync()))
        {
            Assert.True(doc.RootElement.GetProperty("stats").GetProperty("occupancy").GetInt32() > 0);
            Assert.True(doc.RootElement.GetProperty("portfolio").GetProperty("totalUnits").GetInt32() >= 2);
            Assert.Contains(
                doc.RootElement.GetProperty("properties").EnumerateArray(),
                item => item.GetProperty("name").GetString() == "Edificio Demo");
        }
    }

    [Fact]
    public async Task PostAuthLogin_ExceedingAuthRateLimit_ShouldReturn429WithProblemDetailsAndMessage()
    {
        using var isolatedFactory = _fixture.Factory.WithWebHostBuilder(_ => { });
        using var client = isolatedFactory.CreateClient();

        for (var i = 0; i < 10; i++)
        {
            var attempt = await client.PostAsJsonAsync(
                "/api/auth/login",
                new
                {
                    email = "propietario@rentura.local",
                    password = "WrongPassword-2026!",
                    role = "OWNER",
                });
            Assert.Equal(HttpStatusCode.Unauthorized, attempt.StatusCode);
        }

        var limitedResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                email = "propietario@rentura.local",
                password = "WrongPassword-2026!",
                role = "OWNER",
            });

        Assert.Equal(HttpStatusCode.TooManyRequests, limitedResponse.StatusCode);

        using var payload = await JsonDocument.ParseAsync(await limitedResponse.Content.ReadAsStreamAsync());
        Assert.Equal(429, payload.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("RateLimit.Exceeded", payload.RootElement.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(payload.RootElement.GetProperty("message").GetString()));
    }
}
