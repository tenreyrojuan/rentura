using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Maintenance;
using Rentura.Domain.Organizations;
using Rentura.Domain.Payments;
using Rentura.Domain.Properties;
using Rentura.Domain.Tenants;

namespace Rentura.Application.UnitTests.Persistence;

public sealed class RenturaDbContextTests
{
    [Fact]
    public void CreateDbContext_WithFakeTimeProvider_ShouldUseInMemoryDatabase()
    {
        var fakeTimeProvider = new FakeTimeProvider(
            new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero));

        using var dbContext = TestDbContextFactory.Create(fakeTimeProvider);

        Assert.True(dbContext.Database.IsInMemory());
    }

    [Fact]
    public void FakeCurrentUser_ShouldExposeConfiguredClaims()
    {
        var userId = Guid.NewGuid();
        var organizationId = Guid.NewGuid();
        var currentUser = new FakeCurrentUser(userId, organizationId, UserRole.Owner);

        Assert.True(currentUser.IsAuthenticated);
        Assert.Equal(userId, currentUser.UserId);
        Assert.Equal(organizationId, currentUser.OrganizationId);
        Assert.Equal(UserRole.Owner, currentUser.Role);
    }

    [Fact]
    public async Task SaveChangesAsync_WithAllDomainAggregates_ShouldPersistAndApplyAuditTimestamps()
    {
        var now = new DateTimeOffset(2026, 12, 8, 9, 0, 0, TimeSpan.Zero);
        var fakeTimeProvider = new FakeTimeProvider(now);
        await using var dbContext = TestDbContextFactory.Create(fakeTimeProvider);

        var org = Organization.Create(
            "Rentura Demo",
            Slug.Create("rentura-demo").Value,
            CultureCode.Default).Value;
        var owner = User.Create(
            Email.Create("owner@rentura.local").Value,
            PersonName.Create("Alex Propietario").Value,
            "hashed").Value;
        owner.AddMembership(org.Id, UserRole.Owner, MembershipStatus.Active);

        var tenant = User.Create(
            Email.Create("tenant@rentura.local").Value,
            PersonName.Create("Sam Inquilino").Value,
            "hashed").Value;
        tenant.AddMembership(org.Id, UserRole.Tenant, MembershipStatus.Active);

        var property = Property.Create(
            org.Id,
            "Edificio Demo",
            Address.Create("Av. Belgrano 1200", "San Miguel de Tucumán").Value).Value;
        var unit = property.AddUnit("2A", Money.Create(320_000m).Value).Value;
        property.MarkUnitOccupied(unit.Id);

        var lease = Lease.Create(
            org.Id,
            unit.Id,
            tenant.Id,
            now,
            now.AddYears(1),
            unit.MonthlyRent,
            Money.Create(320_000m).Value,
            dueDay: 10,
            adjustmentIndex: AdjustmentIndex.Icl,
            adjustmentFrequencyMonths: 6,
            roundingRule: RoundingRule.TenPesos,
            initialStatus: LeaseStatus.Active).Value;

        var invitation = TenantInvitation.Create(
            org.Id,
            owner.Id,
            Email.Create("nuevo@rentura.local").Value,
            PersonName.Create("Nuevo Inquilino").Value,
            "token-hash",
            now.AddDays(7),
            now).Value;

        var payment = RentalPayment.Create(
            org.Id,
            lease.Id,
            owner.Id,
            PaymentCategory.Rent,
            "",
            "2026-12",
            lease.MonthlyRent,
            now.AddDays(5),
            "Alquiler diciembre",
            "REF-1").Value;

        var ticket = MaintenanceTicket.Create(
            org.Id,
            unit.Id,
            tenant.Id,
            "Revisar calefón",
            "Demora en encender",
            MaintenanceCategory.Gas,
            TicketPriority.High).Value;
        ticket.AddQuote("Gasista Pérez", Money.Create(45_000m).Value, "Cambio diafragma");

        dbContext.Organizations.Add(org);
        dbContext.Users.AddRange(owner, tenant);
        dbContext.Properties.Add(property);
        dbContext.Leases.Add(lease);
        dbContext.TenantInvitations.Add(invitation);
        dbContext.RentalPayments.Add(payment);
        dbContext.MaintenanceTickets.Add(ticket);

        await dbContext.SaveChangesAsync();

        dbContext.ChangeTracker.Clear();

        var loadedOrg = await dbContext.Organizations
            .SingleAsync(o => o.Id == org.Id);
        Assert.Equal("Rentura Demo", loadedOrg.Name);

        var loadedLease = await dbContext.Leases.SingleAsync(l => l.Id == lease.Id);
        Assert.Equal(now, loadedLease.CreatedAt);
        Assert.Equal(Currency.Ars, loadedLease.Currency);

        var loadedProperty = await dbContext.Properties
            .Include(p => p.Units)
            .SingleAsync(p => p.Id == property.Id);
        Assert.Equal("Av. Belgrano 1200", loadedProperty.Address.Street);
        Assert.Equal("San Miguel de Tucumán", loadedProperty.Address.City);
        Assert.Equal(now, loadedProperty.CreatedAt);
        Assert.Equal(now, loadedProperty.UpdatedAt);
        Assert.Single(loadedProperty.Units);
        Assert.Equal(320_000m, loadedProperty.Units.Single().MonthlyRent.Amount);

        var loadedTicket = await dbContext.MaintenanceTickets
            .Include(t => t.Quotes)
            .SingleAsync(t => t.Id == ticket.Id);
        Assert.Equal(TicketStatus.WaitingQuote, loadedTicket.Status);
        Assert.Single(loadedTicket.Quotes);
        Assert.Equal(45_000m, loadedTicket.Quotes.Single().Amount.Amount);
        Assert.Equal(now, loadedTicket.Quotes.Single().CreatedAt);
        Assert.Empty(loadedTicket.DomainEvents);
    }
}
