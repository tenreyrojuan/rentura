using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Rentura.Infrastructure.Seed;
using Rentura.Persistence;

namespace Rentura.Api.IntegrationTests;

public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string TestConnectionString =
        "Host=localhost;Port=5433;Database=rentura_api_tests;Username=postgres;Password=postgres";

    private const string TestSigningKey = "test-integration-signing-key-rentura-api-minimum-32-bytes";

    public async Task ResetAndSeedDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<RenturaDbContext>();
        await dbContext.Database.EnsureDeletedAsync();
        await dbContext.Database.MigrateAsync();

        var seeder = scope.ServiceProvider.GetRequiredService<DemoDataSeeder>();
        await seeder.SeedAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, configBuilder) =>
        {
            configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Rentura"] = TestConnectionString,
                ["Jwt:SigningKey"] = TestSigningKey,
                ["Jwt:Issuer"] = "Rentura.Api.Tests",
                ["Jwt:Audience"] = "Rentura.Client.Tests",
                ["Jwt:AccessTokenMinutes"] = "15",
                ["Jwt:RefreshTokenDays"] = "30",
                ["Smtp:Host"] = "localhost",
                ["Smtp:Port"] = "1025",
                ["Smtp:EnableSsl"] = "false",
                ["Smtp:From"] = "tests@rentura.local",
                ["Database:ApplyMigrationsOnStartup"] = "false",
                ["Seed:Enabled"] = "false",
                ["Seed:OrganizationName"] = "Rentura Demo",
                ["Seed:OwnerEmail"] = "propietario@rentura.local",
                ["Seed:OwnerPassword"] = "Rentura-Owner-2026!",
                ["Seed:TenantEmail"] = "inquilino@rentura.local",
                ["Seed:TenantPassword"] = "Rentura-Tenant-2026!",
                ["Cors:AllowedOrigins:0"] = "http://localhost:5173",
                ["Client:Url"] = "http://localhost:5173",
            });
        });
    }
}
