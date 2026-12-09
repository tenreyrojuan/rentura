using System.Buffers.Text;
using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Rentura.Application.Abstractions;
using Rentura.Domain.Identity;

namespace Rentura.Api.IntegrationTests;

public sealed class SmokeTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public SmokeTests(CustomWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task GetHealth_ShouldReturnOkHealthyAndCorrelationIdHeader()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", body);
        Assert.True(response.Headers.TryGetValues("X-Correlation-Id", out var values));
        Assert.False(string.IsNullOrWhiteSpace(values.Single()));
    }

    [Fact]
    public async Task GetHealth_WithIncomingCorrelationId_ShouldEchoCorrelationIdHeader()
    {
        using var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Add("X-Correlation-Id", "corr-rentura-001");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.TryGetValues("X-Correlation-Id", out var values));
        Assert.Equal("corr-rentura-001", values.Single());
    }

    [Fact]
    public void ServiceProvider_ShouldResolveCoreSecurityAndEmailAdapters()
    {
        using var scope = _factory.Services.CreateScope();
        var provider = scope.ServiceProvider;

        var tokenIssuer = provider.GetRequiredService<IAccessTokenIssuer>();
        var refreshGenerator = provider.GetRequiredService<IRefreshTokenGenerator>();
        var passwordHasher = provider.GetRequiredService<IPasswordHasher>();
        var tokenHasher = provider.GetRequiredService<ITokenHasher>();
        var emailSender = provider.GetRequiredService<IEmailSender>();

        Assert.NotNull(emailSender);

        var userId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var issued = tokenIssuer.Issue(userId, orgId, UserRole.Owner);

        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(issued.Token);
        Assert.Equal(userId.ToString(), jwt.Subject);
        Assert.Equal(orgId.ToString(), jwt.GetClaim("organization_id").Value);
        Assert.Equal("OWNER", jwt.GetClaim("role").Value);

        var refreshToken = refreshGenerator.Generate();
        var decodedBytes = Base64Url.DecodeFromChars(refreshToken);
        Assert.Equal(64, decodedBytes.Length);

        var hashedToken = tokenHasher.Hash(refreshToken);
        Assert.Equal(64, hashedToken.Length);
        Assert.Equal(hashedToken, tokenHasher.Hash(refreshToken));

        var passwordHash = passwordHasher.Hash("Rentura-Owner-2026!");
        Assert.True(passwordHasher.Verify(passwordHash, "Rentura-Owner-2026!"));
        Assert.False(passwordHasher.Verify(passwordHash, "WrongPassword!"));
    }

    [Fact]
    public void ProductionEnvironment_WithoutSmtpHost_ShouldFailOptionsValidationOnStartup()
    {
        using var invalidFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.ConfigureAppConfiguration((_, configBuilder) =>
            {
                configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Smtp:Host"] = string.Empty,
                });
            });
        });

        Assert.Throws<OptionsValidationException>(() => invalidFactory.CreateClient());
    }

    [Fact]
    public void ShortJwtSigningKey_ShouldFailOptionsValidationOnStartup()
    {
        using var invalidFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, configBuilder) =>
            {
                configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Jwt:SigningKey"] = "too-short-key",
                });
            });
        });

        Assert.Throws<OptionsValidationException>(() => invalidFactory.CreateClient());
    }

    [Fact]
    public async Task DevelopmentEnvironment_ShouldExposeSwaggerWithBearerAndUseDevEmailSender()
    {
        using var devFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, configBuilder) =>
            {
                configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Smtp:Host"] = string.Empty,
                    ["Database:ApplyMigrationsOnStartup"] = "false",
                    ["Seed:Enabled"] = "false",
                });
            });
        });

        using var client = devFactory.CreateClient();
        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var swaggerJson = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("\"Bearer\"", swaggerJson, StringComparison.Ordinal);

        using var scope = devFactory.Services.CreateScope();
        var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSender>();
        var clientUrlProvider = scope.ServiceProvider.GetRequiredService<IClientUrlProvider>();
        Assert.Equal("DevelopmentLogEmailSender", emailSender.GetType().Name);
        Assert.Equal("http://localhost:5173", clientUrlProvider.GetBaseUrl());

        var delivery = await emailSender.SendAsync(
            new EmailMessage("inquilino@rentura.local", "Prueba", "<p>Hola</p>"));
        Assert.True(delivery.IsSimulated);
    }
}
