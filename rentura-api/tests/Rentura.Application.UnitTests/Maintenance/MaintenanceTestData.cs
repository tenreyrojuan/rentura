using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;
using Rentura.Persistence;

namespace Rentura.Application.UnitTests.Maintenance;

internal static class MaintenanceTestData
{
    public static Organization CreateOrganization(string name = "Rentura Demo", string slug = "rentura-demo") =>
        Organization.Create(name, Slug.Create(slug).Value, CultureCode.Default).Value;

    public static User CreateMemberUser(
        OrganizationId organizationId,
        string email,
        string name,
        UserRole role)
    {
        var user = User.Create(
            Email.Create(email).Value,
            PersonName.Create(name).Value,
            "hashed").Value;
        user.AddMembership(organizationId, role, MembershipStatus.Active);
        return user;
    }

    public static (Property Property, Unit Unit) CreatePropertyWithUnit(
        OrganizationId organizationId,
        string propertyName,
        string unitNumber,
        decimal monthlyRent = 300_000m)
    {
        var property = Property.Create(
            organizationId,
            propertyName,
            Address.Create("Av. Belgrano 1200", "Tucumán").Value).Value;
        var unit = property.AddUnit(unitNumber, Money.Create(monthlyRent).Value).Value;
        return (property, unit);
    }

    public static Lease CreateLease(
        OrganizationId organizationId,
        UnitId unitId,
        UserId tenantId,
        DateTimeOffset startsAt,
        LeaseStatus status = LeaseStatus.Active) =>
        Lease.Create(
            organizationId,
            unitId,
            tenantId,
            startsAt,
            startsAt.AddYears(1),
            Money.Create(300_000m).Value,
            Money.Zero(),
            dueDay: 10,
            initialStatus: status == LeaseStatus.Terminated ? LeaseStatus.Active : status).Value;

    public static async Task SaveAndClearAsync(RenturaDbContext dbContext)
    {
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();
    }
}
