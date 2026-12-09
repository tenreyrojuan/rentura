using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Rentura.Application.Abstractions;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Maintenance;
using Rentura.Domain.Organizations;
using Rentura.Domain.Payments;
using Rentura.Domain.Properties;
using Rentura.Infrastructure.Options;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Infrastructure.Seed;

public sealed class DemoDataSeeder
{
    private const string DemoOrganizationSlug = "rentura-demo";
    private const string DemoOwnerName = "Alex Propietario";
    private const string DemoTenantName = "Sam Inquilino";
    private const string DemoPropertyName = "Edificio Demo";
    private const string DemoPropertyStreet = "Av. Belgrano 1200";
    private const string DemoPropertyCity = "San Miguel de Tucumán";
    private const string DemoOccupiedUnitNumber = "2A";
    private const string DemoAvailableUnitNumber = "3B";
    private const decimal DemoOccupiedUnitRent = 320000m;
    private const decimal DemoAvailableUnitRent = 350000m;
    private const string DemoTicketTitle = "Revisar calefón de unidad 2A";
    private const string DemoTicketDescription = "El agua caliente demora en salir. Solicitud de demostración.";
    private const string DemoPaymentDescription = "Alquiler mensual unidad 2A";

    private readonly RenturaDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IOptions<SeedOptions> _seedOptions;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<DemoDataSeeder> _logger;

    public DemoDataSeeder(
        RenturaDbContext dbContext,
        IPasswordHasher passwordHasher,
        IOptions<SeedOptions> seedOptions,
        TimeProvider timeProvider,
        ILogger<DemoDataSeeder> logger)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(passwordHasher);
        ArgumentNullException.ThrowIfNull(seedOptions);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _seedOptions = seedOptions;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var options = _seedOptions.Value;

        if (string.IsNullOrWhiteSpace(options.OwnerPassword) ||
            string.IsNullOrWhiteSpace(options.TenantPassword))
        {
            throw new InvalidOperationException(
                "Las contraseñas demo de propietario e inquilino son obligatorias cuando Seed:Enabled está habilitado.");
        }

        var ownerEmail = EnsureSuccess(
            Rentura.Domain.Common.Email.Create(options.OwnerEmail),
            nameof(SeedOptions.OwnerEmail));
        var tenantEmail = EnsureSuccess(
            Rentura.Domain.Common.Email.Create(options.TenantEmail),
            nameof(SeedOptions.TenantEmail));

        if (ownerEmail == tenantEmail)
        {
            throw new InvalidOperationException(
                "Las cuentas demo de propietario e inquilino deben tener correos distintos.");
        }

        var slug = EnsureSuccess(Slug.Create(DemoOrganizationSlug), nameof(DemoOrganizationSlug));

        var organizationExists = await _dbContext.Organizations
            .AsNoTracking()
            .AnyAsync(organization => organization.Slug == slug, cancellationToken);

        var ownerExists = await _dbContext.Users
            .AsNoTracking()
            .AnyAsync(user => user.Email == ownerEmail, cancellationToken);

        var tenantExists = await _dbContext.Users
            .AsNoTracking()
            .AnyAsync(user => user.Email == tenantEmail, cancellationToken);

        if (organizationExists || ownerExists || tenantExists)
        {
            _logger.LogInformation("Los datos demo ya existen; se omite la carga inicial.");
            return;
        }

        var organization = EnsureSuccess(
            Organization.Create(options.OrganizationName, slug, CultureCode.Default),
            nameof(Organization));

        var ownerName = EnsureSuccess(PersonName.Create(DemoOwnerName), nameof(DemoOwnerName));
        var ownerPasswordHash = _passwordHasher.Hash(options.OwnerPassword);
        var owner = EnsureSuccess(User.Create(ownerEmail, ownerName, ownerPasswordHash), "OwnerUser");
        EnsureSuccess(
            owner.AddMembership(organization.Id, UserRole.Owner, MembershipStatus.Active),
            "OwnerMembership");

        var tenantName = EnsureSuccess(PersonName.Create(DemoTenantName), nameof(DemoTenantName));
        var tenantPasswordHash = _passwordHasher.Hash(options.TenantPassword);
        var tenant = EnsureSuccess(User.Create(tenantEmail, tenantName, tenantPasswordHash), "TenantUser");
        EnsureSuccess(
            tenant.AddMembership(organization.Id, UserRole.Tenant, MembershipStatus.Active),
            "TenantMembership");

        var address = EnsureSuccess(Address.Create(DemoPropertyStreet, DemoPropertyCity), nameof(Address));
        var property = EnsureSuccess(
            Property.Create(organization.Id, DemoPropertyName, address),
            nameof(Property));

        var occupiedRent = EnsureSuccess(Money.Create(DemoOccupiedUnitRent, Currency.Ars), nameof(DemoOccupiedUnitRent));
        var availableRent = EnsureSuccess(Money.Create(DemoAvailableUnitRent, Currency.Ars), nameof(DemoAvailableUnitRent));

        var occupiedUnit = EnsureSuccess(property.AddUnit(DemoOccupiedUnitNumber, occupiedRent), DemoOccupiedUnitNumber);
        EnsureSuccess(property.MarkUnitOccupied(occupiedUnit.Id), nameof(Property.MarkUnitOccupied));
        EnsureSuccess(property.AddUnit(DemoAvailableUnitNumber, availableRent), DemoAvailableUnitNumber);

        var utcNow = _timeProvider.GetUtcNow().ToUniversalTime();
        var startsAt = utcNow.AddMonths(-2);
        var endsAt = startsAt.AddYears(1);

        var lease = EnsureSuccess(
            Lease.Create(
                organization.Id,
                occupiedUnit.Id,
                tenant.Id,
                startsAt,
                endsAt,
                occupiedRent,
                occupiedRent,
                Lease.DefaultDueDay,
                AdjustmentIndex.None,
                null,
                RoundingRule.None,
                LeaseStatus.Active),
            nameof(Lease));

        var ticket = EnsureSuccess(
            MaintenanceTicket.Create(
                organization.Id,
                occupiedUnit.Id,
                tenant.Id,
                DemoTicketTitle,
                DemoTicketDescription,
                MaintenanceCategory.Gas,
                TicketPriority.Normal),
            nameof(MaintenanceTicket));

        var currentPeriodLabel = utcNow.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        var dueAt = new DateTimeOffset(utcNow.Year, utcNow.Month, Lease.DefaultDueDay, 12, 0, 0, TimeSpan.Zero);

        var payment = EnsureSuccess(
            RentalPayment.Create(
                organization.Id,
                lease.Id,
                owner.Id,
                PaymentCategory.Rent,
                string.Empty,
                currentPeriodLabel,
                occupiedRent,
                dueAt,
                DemoPaymentDescription),
            nameof(RentalPayment));

        organization.ClearDomainEvents();
        owner.ClearDomainEvents();
        tenant.ClearDomainEvents();
        property.ClearDomainEvents();
        lease.ClearDomainEvents();
        ticket.ClearDomainEvents();
        payment.ClearDomainEvents();

        _dbContext.Organizations.Add(organization);
        _dbContext.Users.AddRange(owner, tenant);
        _dbContext.Properties.Add(property);
        _dbContext.Leases.Add(lease);
        _dbContext.MaintenanceTickets.Add(ticket);
        _dbContext.RentalPayments.Add(payment);

        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Seed demo completado para la organización {OrganizationName} ({OrganizationSlug}) con propietario {OwnerEmail} e inquilino {TenantEmail}.",
            organization.Name,
            organization.Slug.Value,
            owner.Email.Value,
            tenant.Email.Value);
    }

    private static T EnsureSuccess<T>(Result<T> result, string context)
    {
        if (result.IsFailure)
        {
            throw new InvalidOperationException(
                $"No se pudo crear '{context}' durante el seed demo: {result.Error.Message}");
        }

        return result.Value;
    }

    private static void EnsureSuccess(Result result, string context)
    {
        if (result.IsFailure)
        {
            throw new InvalidOperationException(
                $"No se pudo ejecutar '{context}' durante el seed demo: {result.Error.Message}");
        }
    }
}
