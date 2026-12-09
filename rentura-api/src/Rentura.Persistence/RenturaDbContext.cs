using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rentura.Domain;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Maintenance;
using Rentura.Domain.Organizations;
using Rentura.Domain.Payments;
using Rentura.Domain.Properties;
using Rentura.Domain.Tenants;
using Rentura.Persistence.Configurations.Identity;
using Rentura.Persistence.Configurations.Leasing;
using Rentura.Persistence.Configurations.Maintenance;
using Rentura.Persistence.Configurations.Organizations;
using Rentura.Persistence.Configurations.Payments;
using Rentura.Persistence.Configurations.Properties;
using Rentura.Persistence.Configurations.Tenants;
using Rentura.Persistence.Converters;
using Rentura.Persistence.DomainEvents;
using Rentura.SharedKernel;

namespace Rentura.Persistence;

public sealed class RenturaDbContext : DbContext
{
    private readonly TimeProvider _timeProvider;
    private readonly IDomainEventDispatcher _domainEventDispatcher;

    public RenturaDbContext(DbContextOptions<RenturaDbContext> options)
        : this(options, TimeProvider.System, NullDomainEventDispatcher.Instance)
    {
    }

    [ActivatorUtilitiesConstructor]
    public RenturaDbContext(
        DbContextOptions<RenturaDbContext> options,
        TimeProvider timeProvider,
        IDomainEventDispatcher domainEventDispatcher)
        : base(options)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(domainEventDispatcher);

        _timeProvider = timeProvider;
        _domainEventDispatcher = domainEventDispatcher;
    }

    public DbSet<Organization> Organizations => Set<Organization>();

    public DbSet<User> Users => Set<User>();

    public DbSet<Membership> Memberships => Set<Membership>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Property> Properties => Set<Property>();

    public DbSet<Unit> Units => Set<Unit>();

    public DbSet<Lease> Leases => Set<Lease>();

    public DbSet<TenantInvitation> TenantInvitations => Set<TenantInvitation>();

    public DbSet<RentalPayment> RentalPayments => Set<RentalPayment>();

    public DbSet<MaintenanceTicket> MaintenanceTickets => Set<MaintenanceTicket>();

    public DbSet<MaintenanceQuote> MaintenanceQuotes => Set<MaintenanceQuote>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyAuditTimestamps();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override async Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        ApplyAuditTimestamps();

        var aggregatesWithEvents = ChangeTracker
            .Entries<IHasDomainEvents>()
            .Select(entry => entry.Entity)
            .Where(entity => entity.DomainEvents.Count > 0)
            .ToList();

        var domainEvents = aggregatesWithEvents
            .SelectMany(aggregate => aggregate.DomainEvents)
            .ToList();

        var affectedRows = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);

        foreach (var aggregate in aggregatesWithEvents)
        {
            aggregate.ClearDomainEvents();
        }

        if (domainEvents.Count > 0)
        {
            await _domainEventDispatcher.DispatchAsync(domainEvents, cancellationToken);
        }

        return affectedRows;
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);

        base.ConfigureConventions(configurationBuilder);

        configurationBuilder.Properties<decimal>().HavePrecision(12, 2);

        configurationBuilder.Properties<Email>()
            .HaveConversion<EmailConverter>()
            .HaveMaxLength(Email.MaxLength);
        configurationBuilder.Properties<PersonName>()
            .HaveConversion<PersonNameConverter>()
            .HaveMaxLength(PersonName.MaxLength);
        configurationBuilder.Properties<Currency>()
            .HaveConversion<CurrencyConverter>()
            .HaveMaxLength(Currency.CodeLength);
        configurationBuilder.Properties<Slug>()
            .HaveConversion<SlugConverter>()
            .HaveMaxLength(Slug.MaxLength);
        configurationBuilder.Properties<CultureCode>()
            .HaveConversion<CultureCodeConverter>()
            .HaveMaxLength(CultureCode.MaxLength);

        RegisterStronglyTypedIdConventions(configurationBuilder);
        RegisterEnumConventions(configurationBuilder);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        base.OnModelCreating(modelBuilder);

        var useOwnedTypesForInMemory = string.Equals(
            Database.ProviderName,
            "Microsoft.EntityFrameworkCore.InMemory",
            StringComparison.Ordinal);

        modelBuilder.ApplyConfiguration(new OrganizationConfiguration());
        modelBuilder.ApplyConfiguration(new UserConfiguration());
        modelBuilder.ApplyConfiguration(new MembershipConfiguration());
        modelBuilder.ApplyConfiguration(new RefreshTokenConfiguration());
        modelBuilder.ApplyConfiguration(new PropertyConfiguration(useOwnedTypesForInMemory));
        modelBuilder.ApplyConfiguration(new UnitConfiguration(useOwnedTypesForInMemory));
        modelBuilder.ApplyConfiguration(new LeaseConfiguration(useOwnedTypesForInMemory));
        modelBuilder.ApplyConfiguration(new TenantInvitationConfiguration());
        modelBuilder.ApplyConfiguration(new RentalPaymentConfiguration(useOwnedTypesForInMemory));
        modelBuilder.ApplyConfiguration(new MaintenanceTicketConfiguration());
        modelBuilder.ApplyConfiguration(new MaintenanceQuoteConfiguration(useOwnedTypesForInMemory));
    }

    private static void RegisterStronglyTypedIdConventions(ModelConfigurationBuilder configurationBuilder)
    {
        var assemblies = AppDomain.CurrentDomain
            .GetAssemblies()
            .Where(assembly => !assembly.IsDynamic &&
                               assembly.GetName().Name is { } name &&
                               name.StartsWith("Rentura.", StringComparison.Ordinal))
            .Append(DomainAssemblyReference.Assembly)
            .Distinct();

        foreach (var type in assemblies.SelectMany(GetLoadableTypes))
        {
            if (type.IsAbstract || !type.IsValueType || type.IsGenericTypeDefinition)
            {
                continue;
            }

            var implementsStronglyTypedId = type
                .GetInterfaces()
                .Any(iface => iface.IsGenericType &&
                              iface.GetGenericTypeDefinition() == typeof(IStronglyTypedId<>));

            if (!implementsStronglyTypedId)
            {
                continue;
            }

            var converterType = typeof(StronglyTypedIdValueConverter<>).MakeGenericType(type);
            configurationBuilder.Properties(type).HaveConversion(converterType);
        }
    }

    private static void RegisterEnumConventions(ModelConfigurationBuilder configurationBuilder)
    {
        foreach (var type in GetLoadableTypes(DomainAssemblyReference.Assembly))
        {
            if (!type.IsEnum)
            {
                continue;
            }

            var converterType = typeof(UpperSnakeCaseEnumConverter<>).MakeGenericType(type);
            configurationBuilder.Properties(type).HaveConversion(converterType);
        }
    }

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(type => type is not null)!;
        }
    }

    private void ApplyAuditTimestamps()
    {
        var utcNow = _timeProvider.GetUtcNow();

        foreach (var entry in ChangeTracker.Entries<IAuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Property(nameof(IAuditableEntity.CreatedAt)).CurrentValue = utcNow;
                entry.Property(nameof(IAuditableEntity.UpdatedAt)).CurrentValue = utcNow;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(nameof(IAuditableEntity.UpdatedAt)).CurrentValue = utcNow;
            }
        }

        foreach (var entry in ChangeTracker.Entries<ICreatedEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                var property = entry.Property(nameof(ICreatedEntity.CreatedAt));
                if (property.CurrentValue is DateTimeOffset current && current == default)
                {
                    property.CurrentValue = utcNow;
                }
            }
        }
    }
}
