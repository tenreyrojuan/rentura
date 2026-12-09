using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Rentura.Api.IntegrationTests;

public sealed class AuthEndpointsValidationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public AuthEndpointsValidationTests(CustomWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task PostAuthLogin_WithMissingFieldsOrInvalidRole_ShouldReturnBadRequestProblemWithSpanishMessage()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = "owner@rentura.local", password = "secret", role = "ADMIN" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var payload = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal(
            "Completa correo, contraseña y perfil.",
            payload.RootElement.GetProperty("message").GetString());
        Assert.Equal(
            "Auth.MissingLoginCredentials",
            payload.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task PostAuthRefresh_WithMissingRefreshToken_ShouldReturnBadRequestProblemWithSpanishMessage()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/refresh",
            new { refreshToken = string.Empty });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var payload = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal(
            "Falta el token de renovación.",
            payload.RootElement.GetProperty("message").GetString());
        Assert.Equal(
            "Auth.MissingRefreshToken",
            payload.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task PostAuthLogout_WithoutRefreshToken_ShouldReturnOkSuccessTrue()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/logout", new { });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var payload = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.True(payload.RootElement.GetProperty("success").GetBoolean());
    }
}
