using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.Domain.Payments;
using Rentura.Domain.Properties;
using Rentura.Persistence;

namespace Rentura.Application.UnitTests.Payments;

internal static class PaymentTestDataBuilder
{
    public static async Task<SeededLeaseGraph> SeedOrganizationWithLeaseAsync(
        RenturaDbContext dbContext,
        string orgSlug = "rentura-demo",
        string tenantEmail = "inquilino@rentura.local",
        string unitNumber = "2A",
        decimal monthlyRent = 320_000m,
        int dueDay = 10,
        LeaseStatus leaseStatus = LeaseStatus.Active)
    {
        var org = Organization.Create(
            "Rentura Demo",
            Slug.Create(orgSlug).Value,
            CultureCode.Default).Value;

        var owner = User.Create(
            Email.Create($"owner-{Guid.NewGuid():N}@rentura.local").Value,
            PersonName.Create("Alex Propietario").Value,
            "hashed").Value;
        owner.AddMembership(org.Id, UserRole.Owner, MembershipStatus.Active);

        var tenant = User.Create(
            Email.Create(tenantEmail).Value,
            PersonName.Create("Sam Inquilino").Value,
            "hashed").Value;
        tenant.AddMembership(org.Id, UserRole.Tenant, MembershipStatus.Active);

        var property = Property.Create(
            org.Id,
            "Edificio Demo",
            Address.Create("Av. Belgrano 1200", "San Miguel de Tucumán").Value).Value;
        var unit = property.AddUnit(unitNumber, Money.Create(monthlyRent).Value).Value;
        if (leaseStatus == LeaseStatus.Active)
        {
            property.MarkUnitOccupied(unit.Id);
        }

        var startsAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var endsAt = startsAt.AddYears(1);
        var lease = Lease.Create(
            org.Id,
            unit.Id,
            tenant.Id,
            startsAt,
            endsAt,
            unit.MonthlyRent,
            unit.MonthlyRent,
            dueDay: dueDay,
            initialStatus: leaseStatus == LeaseStatus.Active ? LeaseStatus.Active : LeaseStatus.Draft).Value;

        if (leaseStatus == LeaseStatus.Terminated)
        {
            lease.Terminate();
        }
        else if (leaseStatus == LeaseStatus.Expired)
        {
            lease.Activate(false);
            lease.Expire();
        }

        dbContext.Organizations.Add(org);
        dbContext.Users.AddRange(owner, tenant);
        dbContext.Properties.Add(property);
        dbContext.Leases.Add(lease);
        await dbContext.SaveChangesAsync();

        return new SeededLeaseGraph(org, owner, tenant, property, unit, lease);
    }

    public static async Task<RentalPayment> SeedPaymentAsync(
        RenturaDbContext dbContext,
        SeededLeaseGraph graph,
        PaymentCategory category,
        string provider,
        string periodLabel,
        decimal amount,
        DateTimeOffset dueAt,
        string? description = null,
        string? reference = null)
    {
        var payment = RentalPayment.Create(
            graph.Organization.Id,
            graph.Lease.Id,
            graph.Owner.Id,
            category,
            provider,
            periodLabel,
            Money.Create(amount, graph.Lease.Currency).Value,
            dueAt,
            description,
            reference).Value;

        dbContext.RentalPayments.Add(payment);
        await dbContext.SaveChangesAsync();
        return payment;
    }

    internal sealed record SeededLeaseGraph(
        Organization Organization,
        User Owner,
        User Tenant,
        Property Property,
        Unit Unit,
        Lease Lease);
}
