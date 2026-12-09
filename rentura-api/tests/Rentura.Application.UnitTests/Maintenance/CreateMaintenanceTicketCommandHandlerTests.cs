using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Features.Maintenance.Common;
using Rentura.Application.Features.Maintenance.CreateTicket;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Maintenance;

namespace Rentura.Application.UnitTests.Maintenance;

public sealed class CreateMaintenanceTicketCommandHandlerTests
{
    [Fact]
    public async Task Handle_AsTenantWithActiveLease_ShouldCreateOpenTicketWithDefaultsOrParsedEnums()
    {
        var now = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        await using var dbContext = TestDbContextFactory.Create(new FakeTimeProvider(now));

        var org = MaintenanceTestData.CreateOrganization();
        dbContext.Organizations.Add(org);

        var tenant = MaintenanceTestData.CreateMemberUser(org.Id, "tenant@rentura.local", "Sam Inquilino", UserRole.Tenant);
        dbContext.Users.Add(tenant);

        var (property, unit) = MaintenanceTestData.CreatePropertyWithUnit(org.Id, "Edificio Demo", "2A");
        dbContext.Properties.Add(property);

        var lease = MaintenanceTestData.CreateLease(org.Id, unit.Id, tenant.Id, now, LeaseStatus.Active);
        dbContext.Leases.Add(lease);

        await MaintenanceTestData.SaveAndClearAsync(dbContext);

        var handler = new CreateMaintenanceTicketCommandHandler(
            dbContext,
            new FakeCurrentUser(tenant.Id, org.Id, UserRole.Tenant));

        var result = await handler.Handle(
            new CreateMaintenanceTicketCommand(
                unit.Id.Value.ToString(),
                "  Calefón sin encendido  ",
                "  No sale agua caliente desde ayer.  ",
                null,
                null),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Calefón sin encendido", result.Value.Title);
        Assert.Equal("No sale agua caliente desde ayer.", result.Value.Description);
        Assert.Equal(MaintenanceCategory.Other, result.Value.Category);
        Assert.Equal(TicketPriority.Normal, result.Value.Priority);
        Assert.Equal(TicketStatus.Open, result.Value.Status);
        Assert.Equal(unit.Id.Value, result.Value.Unit.Id);
        Assert.Equal("2A", result.Value.Unit.Number);
        Assert.Equal("Edificio Demo", result.Value.Unit.PropertyName);
        Assert.Empty(result.Value.Quotes);

        var saved = await dbContext.MaintenanceTickets.SingleAsync();
        Assert.Equal(org.Id, saved.OrganizationId);
        Assert.Equal(tenant.Id, saved.ReportedById);
        Assert.Equal(now, saved.CreatedAt);
    }

    [Fact]
    public async Task Handle_AsTenantWithoutActiveLeaseOrOtherOrgUnit_ShouldReturnForbidden()
    {
        var now = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        await using var dbContext = TestDbContextFactory.Create(new FakeTimeProvider(now));

        var org1 = MaintenanceTestData.CreateOrganization("Org 1", "org-1");
        var org2 = MaintenanceTestData.CreateOrganization("Org 2", "org-2");
        dbContext.Organizations.AddRange(org1, org2);

        var tenant = MaintenanceTestData.CreateMemberUser(org1.Id, "tenant@rentura.local", "Sam", UserRole.Tenant);
        var otherTenant = MaintenanceTestData.CreateMemberUser(org1.Id, "other@rentura.local", "Other", UserRole.Tenant);
        dbContext.Users.AddRange(tenant, otherTenant);

        var (prop1, unitDraft) = MaintenanceTestData.CreatePropertyWithUnit(org1.Id, "Edificio 1", "1A");
        var unitOtherTenant = prop1.AddUnit("1B", Money.Create(300_000m).Value).Value;
        var (prop2, unitOtherOrg) = MaintenanceTestData.CreatePropertyWithUnit(org2.Id, "Edificio 2", "2A");
        dbContext.Properties.AddRange(prop1, prop2);

        dbContext.Leases.AddRange(
            MaintenanceTestData.CreateLease(org1.Id, unitDraft.Id, tenant.Id, now, LeaseStatus.Draft),
            MaintenanceTestData.CreateLease(org1.Id, unitOtherTenant.Id, otherTenant.Id, now, LeaseStatus.Active),
            MaintenanceTestData.CreateLease(org2.Id, unitOtherOrg.Id, tenant.Id, now, LeaseStatus.Active));

        await MaintenanceTestData.SaveAndClearAsync(dbContext);

        var handler = new CreateMaintenanceTicketCommandHandler(
            dbContext,
            new FakeCurrentUser(tenant.Id, org1.Id, UserRole.Tenant));

        foreach (var forbiddenUnitId in new[] { unitDraft.Id.Value, unitOtherTenant.Id.Value, unitOtherOrg.Id.Value, Guid.NewGuid() })
        {
            var result = await handler.Handle(
                new CreateMaintenanceTicketCommand(
                    forbiddenUnitId.ToString(),
                    "Problema",
                    "Detalle del problema",
                    "PLUMBING",
                    "HIGH"),
                CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(MaintenanceErrors.UnitAccessForbidden, result.Error);
        }

        Assert.Empty(await dbContext.MaintenanceTickets.ToListAsync());
    }

    [Fact]
    public async Task Handle_AsOwner_ShouldCreateForOrgUnitAndRejectOtherOrgUnit()
    {
        var now = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        await using var dbContext = TestDbContextFactory.Create(new FakeTimeProvider(now));

        var org1 = MaintenanceTestData.CreateOrganization("Org 1", "org-1");
        var org2 = MaintenanceTestData.CreateOrganization("Org 2", "org-2");
        dbContext.Organizations.AddRange(org1, org2);

        var owner = MaintenanceTestData.CreateMemberUser(org1.Id, "owner@rentura.local", "Alex", UserRole.Owner);
        dbContext.Users.Add(owner);

        var (prop1, unit1) = MaintenanceTestData.CreatePropertyWithUnit(org1.Id, "Edificio 1", "1A");
        var (prop2, unit2) = MaintenanceTestData.CreatePropertyWithUnit(org2.Id, "Edificio 2", "2A");
        dbContext.Properties.AddRange(prop1, prop2);

        await MaintenanceTestData.SaveAndClearAsync(dbContext);

        var handler = new CreateMaintenanceTicketCommandHandler(
            dbContext,
            new FakeCurrentUser(owner.Id, org1.Id, UserRole.Owner));

        var okResult = await handler.Handle(
            new CreateMaintenanceTicketCommand(
                unit1.Id.Value.ToString(),
                "Pintura pasillo",
                "Humedad en pared",
                "COMMON_AREA",
                "HIGH"),
            CancellationToken.None);

        Assert.True(okResult.IsSuccess);
        Assert.Equal(MaintenanceCategory.CommonArea, okResult.Value.Category);
        Assert.Equal(TicketPriority.High, okResult.Value.Priority);

        var crossOrgResult = await handler.Handle(
            new CreateMaintenanceTicketCommand(
                unit2.Id.Value.ToString(),
                "Pintura pasillo",
                "Humedad en pared",
                "COMMON_AREA",
                "HIGH"),
            CancellationToken.None);

        Assert.True(crossOrgResult.IsFailure);
        Assert.Equal(MaintenanceErrors.UnitAccessForbidden, crossOrgResult.Error);
    }

    [Theory]
    [InlineData(null, "Título", "Descripción", "OTHER", "NORMAL")]
    [InlineData("not-a-guid", "Título", "Descripción", "OTHER", "NORMAL")]
    [InlineData("00000000-0000-0000-0000-000000000000", "Título", "Descripción", "OTHER", "NORMAL")]
    [InlineData("11111111-1111-1111-1111-111111111111", "  ", "Descripción", "OTHER", "NORMAL")]
    [InlineData("11111111-1111-1111-1111-111111111111", "Título", "   ", "OTHER", "NORMAL")]
    [InlineData("11111111-1111-1111-1111-111111111111", "Título", "Descripción", "", "NORMAL")]
    [InlineData("11111111-1111-1111-1111-111111111111", "Título", "Descripción", "Plumbing", "NORMAL")]
    [InlineData("11111111-1111-1111-1111-111111111111", "Título", "Descripción", "OTHER", "urgent")]
    public async Task Handle_WithInvalidInput_ShouldReturnValidationErrorBeforeUnitLookup(
        string? unitId,
        string? title,
        string? description,
        string? category,
        string? priority)
    {
        await using var dbContext = TestDbContextFactory.Create();
        var handler = new CreateMaintenanceTicketCommandHandler(
            dbContext,
            new FakeCurrentUser(Guid.NewGuid(), Guid.NewGuid(), UserRole.Tenant));

        var result = await handler.Handle(
            new CreateMaintenanceTicketCommand(unitId, title, description, category, priority),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(MaintenanceErrors.InvalidTicketInput, result.Error);
    }
}
