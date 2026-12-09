using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Organizations;
using Rentura.Persistence;

namespace Rentura.Api.IntegrationTests;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class PostgresAggregateFlowsIntegrationTests
{
    private readonly PostgresIntegrationFixture _fixture;

    public PostgresAggregateFlowsIntegrationTests(PostgresIntegrationFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    [Fact]
    public async Task CreatePropertyAndAddUnit_ThroughAggregate_ShouldPersistInPostgres()
    {
        using var anonClient = _fixture.Factory.CreateClient();
        var ownerToken = await _fixture.LoginAndGetAccessTokenAsync(
            anonClient,
            "propietario@rentura.local",
            "Rentura-Owner-2026!",
            "OWNER");

        using var client = _fixture.CreateAuthorizedClient(ownerToken);

        var createPropertyResponse = await client.PostAsJsonAsync(
            "/api/properties",
            new
            {
                name = "Torre Integración",
                address = "San Martín 850",
                city = "San Miguel de Tucumán",
            });

        Assert.Equal(HttpStatusCode.Created, createPropertyResponse.StatusCode);
        using var propertyDoc = await JsonDocument.ParseAsync(await createPropertyResponse.Content.ReadAsStreamAsync());
        var propertyId = propertyDoc.RootElement.GetProperty("id").GetGuid();
        Assert.Equal("Torre Integración", propertyDoc.RootElement.GetProperty("name").GetString());
        Assert.Equal("San Martín 850", propertyDoc.RootElement.GetProperty("address").GetString());
        Assert.Equal("San Miguel de Tucumán", propertyDoc.RootElement.GetProperty("city").GetString());

        var createUnitResponse = await client.PostAsJsonAsync(
            $"/api/properties/{propertyId}/units",
            new
            {
                number = "4C",
                monthlyRent = 415000.50m,
            });

        Assert.Equal(HttpStatusCode.Created, createUnitResponse.StatusCode);
        using var unitDoc = await JsonDocument.ParseAsync(await createUnitResponse.Content.ReadAsStreamAsync());
        Assert.Equal("4C", unitDoc.RootElement.GetProperty("number").GetString());
        Assert.Equal(415000.50m, unitDoc.RootElement.GetProperty("monthlyRent").GetDecimal());
        Assert.Equal("AVAILABLE", unitDoc.RootElement.GetProperty("status").GetString());

        var listUnitsResponse = await client.GetAsync($"/api/properties/{propertyId}/units");
        Assert.Equal(HttpStatusCode.OK, listUnitsResponse.StatusCode);
        using var listDoc = await JsonDocument.ParseAsync(await listUnitsResponse.Content.ReadAsStreamAsync());
        var listedUnit = Assert.Single(listDoc.RootElement.EnumerateArray());
        Assert.Equal("4C", listedUnit.GetProperty("number").GetString());

        var missingPropertyResponse = await client.GetAsync($"/api/properties/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missingPropertyResponse.StatusCode);
        using var missingDoc = await JsonDocument.ParseAsync(await missingPropertyResponse.Content.ReadAsStreamAsync());
        Assert.Equal("No encontramos esta propiedad.", missingDoc.RootElement.GetProperty("message").GetString());
    }

    [Fact]
    public async Task CreateTicketAddQuoteAndApprove_ThroughAggregate_ShouldPersistInPostgres()
    {
        using var anonClient = _fixture.Factory.CreateClient();
        var ownerToken = await _fixture.LoginAndGetAccessTokenAsync(
            anonClient,
            "propietario@rentura.local",
            "Rentura-Owner-2026!",
            "OWNER");

        using var client = _fixture.CreateAuthorizedClient(ownerToken);

        var ticketsPayload = await client.GetAsync("/api/maintenance/tickets");
        Assert.Equal(HttpStatusCode.OK, ticketsPayload.StatusCode);
        using var initialDoc = await JsonDocument.ParseAsync(await ticketsPayload.Content.ReadAsStreamAsync());
        var unitId = initialDoc.RootElement.GetProperty("requestableUnits")[0].GetProperty("id").GetString()!;

        var createTicketResponse = await client.PostAsJsonAsync(
            "/api/maintenance/tickets",
            new
            {
                unitId,
                title = "Filtración en baño",
                description = "Pérdida en flexible de lavatorio.",
                category = "PLUMBING",
                priority = "HIGH",
            });

        Assert.Equal(HttpStatusCode.Created, createTicketResponse.StatusCode);
        using var ticketDoc = await JsonDocument.ParseAsync(await createTicketResponse.Content.ReadAsStreamAsync());
        var ticketId = ticketDoc.RootElement.GetProperty("id").GetGuid();
        Assert.Equal("OPEN", ticketDoc.RootElement.GetProperty("status").GetString());

        var addQuoteResponse = await client.PostAsJsonAsync(
            $"/api/maintenance/tickets/{ticketId}/quotes",
            new
            {
                vendor = "Plomería Norte",
                amount = 68500.25m,
                notes = "Incluye mano de obra y repuesto.",
            });

        Assert.Equal(HttpStatusCode.Created, addQuoteResponse.StatusCode);
        using var quoteDoc = await JsonDocument.ParseAsync(await addQuoteResponse.Content.ReadAsStreamAsync());
        var quoteId = quoteDoc.RootElement.GetProperty("id").GetGuid();
        Assert.Equal("PENDING", quoteDoc.RootElement.GetProperty("status").GetString());
        Assert.Equal(68500.25m, quoteDoc.RootElement.GetProperty("amount").GetDecimal());

        var approveResponse = await client.PatchAsJsonAsync(
            $"/api/maintenance/tickets/quotes/{quoteId}/decision",
            new { decision = "APPROVED" });

        Assert.Equal(HttpStatusCode.OK, approveResponse.StatusCode);
        using var approvedDoc = await JsonDocument.ParseAsync(await approveResponse.Content.ReadAsStreamAsync());
        Assert.Equal("APPROVED", approvedDoc.RootElement.GetProperty("status").GetString());

        var updatedTicketsResponse = await client.GetAsync("/api/maintenance/tickets");
        Assert.Equal(HttpStatusCode.OK, updatedTicketsResponse.StatusCode);
        using var updatedDoc = await JsonDocument.ParseAsync(await updatedTicketsResponse.Content.ReadAsStreamAsync());
        var matchedTicket = updatedDoc.RootElement
            .GetProperty("tickets")
            .EnumerateArray()
            .Single(item => item.GetProperty("id").GetGuid() == ticketId);

        Assert.Equal("APPROVED", matchedTicket.GetProperty("status").GetString());
        var persistedQuote = Assert.Single(matchedTicket.GetProperty("quotes").EnumerateArray());
        Assert.Equal("APPROVED", persistedQuote.GetProperty("status").GetString());
        Assert.Equal(68500.25m, persistedQuote.GetProperty("amount").GetDecimal());
    }

    [Fact]
    public async Task InviteVerifyAndAcceptForExistingUserInSecondOrg_ShouldInsertMembershipInPostgres()
    {
        using var devFactory = _fixture.Factory.WithWebHostBuilder(builder =>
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

        OrganizationId secondOrgId;
        var secondOwnerEmail = "owner-two@rentura.local";
        const string secondOwnerPassword = "Rentura-Owner2-2026!";

        using (var scope = devFactory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<RenturaDbContext>();
            var passwordHasher = scope.ServiceProvider.GetRequiredService<Rentura.Application.Abstractions.IPasswordHasher>();

            var secondOrg = Organization.Create(
                "Rentura Dos",
                Slug.Create("rentura-dos").Value,
                CultureCode.Default).Value;
            secondOrgId = secondOrg.Id;

            var secondOwner = User.Create(
                Email.Create(secondOwnerEmail).Value,
                PersonName.Create("Segundo Propietario").Value,
                passwordHasher.Hash(secondOwnerPassword)).Value;
            secondOwner.AddMembership(secondOrg.Id, UserRole.Owner, MembershipStatus.Active);

            dbContext.Organizations.Add(secondOrg);
            dbContext.Users.Add(secondOwner);
            await dbContext.SaveChangesAsync();
        }

        using var client = devFactory.CreateClient();
        var secondOwnerToken = await _fixture.LoginAndGetAccessTokenAsync(
            client,
            secondOwnerEmail,
            secondOwnerPassword,
            "OWNER");

        using var authorizedClient = devFactory.CreateClient();
        authorizedClient.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", secondOwnerToken);

        var inviteResponse = await authorizedClient.PostAsJsonAsync(
            "/api/tenants/invitations",
            new
            {
                name = "Sam Inquilino",
                email = "inquilino@rentura.local",
            });

        Assert.Equal(HttpStatusCode.Created, inviteResponse.StatusCode);
        using var inviteDoc = await JsonDocument.ParseAsync(await inviteResponse.Content.ReadAsStreamAsync());
        Assert.False(inviteDoc.RootElement.GetProperty("emailSent").GetBoolean());
        var inviteUrl = inviteDoc.RootElement.GetProperty("inviteUrl").GetString()!;
        var token = Uri.UnescapeDataString(inviteUrl.Split("token=")[1]);

        var verifyResponse = await client.GetAsync($"/api/tenant-invitations/verify?token={Uri.EscapeDataString(token)}");
        Assert.Equal(HttpStatusCode.OK, verifyResponse.StatusCode);
        using var verifyDoc = await JsonDocument.ParseAsync(await verifyResponse.Content.ReadAsStreamAsync());
        Assert.True(verifyDoc.RootElement.GetProperty("accountExists").GetBoolean());

        var acceptResponse = await client.PostAsJsonAsync(
            "/api/tenant-invitations/accept",
            new { token });
        Assert.Equal(HttpStatusCode.OK, acceptResponse.StatusCode);

        using (var verifyScope = devFactory.Services.CreateScope())
        {
            var dbContext = verifyScope.ServiceProvider.GetRequiredService<RenturaDbContext>();
            var tenantUser = await dbContext.Users
                .Include(u => u.Memberships)
                .SingleAsync(u => u.Email == Email.Create("inquilino@rentura.local").Value);

            Assert.Contains(
                tenantUser.Memberships,
                m => m.OrganizationId == secondOrgId &&
                     m.Role == UserRole.Tenant &&
                     m.Status == MembershipStatus.Active);
        }
    }
}
