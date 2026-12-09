using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Rentura.Api.IntegrationTests;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class AuthIntegrationTests
{
    private readonly PostgresIntegrationFixture _fixture;

    public AuthIntegrationTests(PostgresIntegrationFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    [Theory]
    [InlineData("propietario@rentura.local", "Rentura-Owner-2026!", "OWNER", "Alex Propietario")]
    [InlineData("inquilino@rentura.local", "Rentura-Tenant-2026!", "TENANT", "Sam Inquilino")]
    public async Task PostAuthLogin_WithDemoCredentials_ShouldReturnOkWithTokensAndUser(
        string email,
        string password,
        string role,
        string expectedName)
    {
        using var client = _fixture.Factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email, password, role });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var payload = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var root = payload.RootElement;

        var accessToken = root.GetProperty("accessToken").GetString();
        var refreshToken = root.GetProperty("refreshToken").GetString();
        var user = root.GetProperty("user");

        Assert.False(string.IsNullOrWhiteSpace(accessToken));
        Assert.False(string.IsNullOrWhiteSpace(refreshToken));
        Assert.True(Guid.TryParse(user.GetProperty("id").GetString(), out _));
        Assert.Equal(email, user.GetProperty("email").GetString());
        Assert.Equal(expectedName, user.GetProperty("name").GetString());
        Assert.Equal(role, user.GetProperty("role").GetString());
        Assert.True(Guid.TryParse(user.GetProperty("organizationId").GetString(), out _));
        Assert.Equal("Rentura Demo", user.GetProperty("organizationName").GetString());
    }

    [Fact]
    public async Task PostAuthLogin_WithWrongPassword_ShouldReturnUnauthorizedProblemWithSpanishMessage()
    {
        using var client = _fixture.Factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                email = "propietario@rentura.local",
                password = "WrongPassword-2026!",
                role = "OWNER",
            });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        using var payload = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal(
            "El correo o la contraseña no son correctos.",
            payload.RootElement.GetProperty("message").GetString());
        Assert.Equal(
            "Auth.InvalidCredentials",
            payload.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task PostAuthRefreshAndLogout_ShouldRotateAndRevokeTokensInPostgres()
    {
        using var isolatedFactory = _fixture.Factory.WithWebHostBuilder(_ => { });
        using var client = isolatedFactory.CreateClient();

        var loginResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                email = "propietario@rentura.local",
                password = "Rentura-Owner-2026!",
                role = "OWNER",
            });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        using var loginPayload = await JsonDocument.ParseAsync(await loginResponse.Content.ReadAsStreamAsync());
        var firstRefreshToken = loginPayload.RootElement.GetProperty("refreshToken").GetString()!;

        var refreshResponse = await client.PostAsJsonAsync(
            "/api/auth/refresh",
            new { refreshToken = firstRefreshToken });
        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);

        using var refreshPayload = await JsonDocument.ParseAsync(await refreshResponse.Content.ReadAsStreamAsync());
        var secondRefreshToken = refreshPayload.RootElement.GetProperty("refreshToken").GetString()!;
        Assert.NotEqual(firstRefreshToken, secondRefreshToken);

        var replayResponse = await client.PostAsJsonAsync(
            "/api/auth/refresh",
            new { refreshToken = firstRefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, replayResponse.StatusCode);

        var logoutResponse = await client.PostAsJsonAsync(
            "/api/auth/logout",
            new { refreshToken = secondRefreshToken });
        Assert.Equal(HttpStatusCode.OK, logoutResponse.StatusCode);

        var afterLogoutRefresh = await client.PostAsJsonAsync(
            "/api/auth/refresh",
            new { refreshToken = secondRefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, afterLogoutRefresh.StatusCode);
    }
}
