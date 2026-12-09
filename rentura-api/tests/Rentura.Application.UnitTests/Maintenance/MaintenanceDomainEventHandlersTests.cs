using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Maintenance.AddQuote;
using Rentura.Application.Features.Maintenance.Common;
using Rentura.Application.Features.Maintenance.CreateTicket;
using Rentura.Application.Features.Maintenance.DecideQuote;
using Rentura.Application.Features.Maintenance.GetTickets;
using Rentura.Application.Features.Maintenance.UpdateTicketStatus;
using Rentura.Application.UnitTests.Helpers;
using Rentura.Domain.Identity;
using Rentura.Domain.Maintenance.Events;
using Rentura.Persistence;
using Rentura.Persistence.DomainEvents;
using Rentura.SharedKernel;

namespace Rentura.Application.UnitTests.Maintenance;

public sealed class MaintenanceDomainEventHandlersTests
{
    [Fact]
    public void AddApplication_ShouldRegisterAllMaintenanceHandlersAndDomainEventHandlers()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<TimeProvider>(TimeProvider.System);
        services.AddScoped<ICurrentUser>(_ => new FakeCurrentUser(Guid.NewGuid(), Guid.NewGuid(), UserRole.Owner));
        services.AddDbContext<RenturaDbContext>(options =>
            options.UseInMemoryDatabase($"maintenance-di-{Guid.NewGuid():N}"));

        services.AddApplication();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetService<IQueryHandler<GetMaintenanceTicketsQuery, MaintenanceTicketsResponse>>());
        Assert.NotNull(scope.ServiceProvider.GetService<ICommandHandler<CreateMaintenanceTicketCommand, MaintenanceTicketResponse>>());
        Assert.NotNull(scope.ServiceProvider.GetService<ICommandHandler<AddMaintenanceQuoteCommand, MaintenanceQuoteResponse>>());
        Assert.NotNull(scope.ServiceProvider.GetService<ICommandHandler<DecideMaintenanceQuoteCommand, MaintenanceQuoteResponse>>());
        Assert.NotNull(scope.ServiceProvider.GetService<ICommandHandler<UpdateMaintenanceTicketStatusCommand, MaintenanceTicketResponse>>());

        Assert.NotEmpty(scope.ServiceProvider.GetServices<IDomainEventHandler<MaintenanceTicketCreatedDomainEvent>>());
        Assert.NotEmpty(scope.ServiceProvider.GetServices<IDomainEventHandler<MaintenanceQuoteSubmittedDomainEvent>>());
        Assert.NotEmpty(scope.ServiceProvider.GetServices<IDomainEventHandler<MaintenanceQuoteApprovedDomainEvent>>());
        Assert.NotEmpty(scope.ServiceProvider.GetServices<IDomainEventHandler<MaintenanceQuoteRejectedDomainEvent>>());
        Assert.NotEmpty(scope.ServiceProvider.GetServices<IDomainEventHandler<MaintenanceTicketStatusChangedDomainEvent>>());
    }

    [Fact]
    public async Task MaintenanceWorkflow_WithDomainEventDispatcher_ShouldLogAuditEventsWithoutSensitiveData()
    {
        var logEntries = new List<string>();
        var loggerProvider = new RecordingLoggerProvider(logEntries);

        var now = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(now);
        var org = MaintenanceTestData.CreateOrganization();
        var owner = MaintenanceTestData.CreateMemberUser(org.Id, "owner@rentura.local", "Alex", UserRole.Owner);
        var (property, unit) = MaintenanceTestData.CreatePropertyWithUnit(org.Id, "Edificio Demo", "2A");

        var services = new ServiceCollection();
        services.AddLogging(builder => builder.AddProvider(loggerProvider));
        services.AddSingleton<TimeProvider>(timeProvider);
        services.AddScoped<ICurrentUser>(_ => new FakeCurrentUser(owner.Id, org.Id, UserRole.Owner));
        services.AddScoped<IDomainEventDispatcher, ServiceProviderDomainEventDispatcher>();
        services.AddDbContext<RenturaDbContext>(options =>
            options.UseInMemoryDatabase($"maintenance-events-{Guid.NewGuid():N}"));
        services.AddApplication();

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<RenturaDbContext>();
        dbContext.Organizations.Add(org);
        dbContext.Users.Add(owner);
        dbContext.Properties.Add(property);
        await dbContext.SaveChangesAsync();

        var createHandler = scope.ServiceProvider
            .GetRequiredService<ICommandHandler<CreateMaintenanceTicketCommand, MaintenanceTicketResponse>>();
        var addQuoteHandler = scope.ServiceProvider
            .GetRequiredService<ICommandHandler<AddMaintenanceQuoteCommand, MaintenanceQuoteResponse>>();
        var decideQuoteHandler = scope.ServiceProvider
            .GetRequiredService<ICommandHandler<DecideMaintenanceQuoteCommand, MaintenanceQuoteResponse>>();
        var updateStatusHandler = scope.ServiceProvider
            .GetRequiredService<ICommandHandler<UpdateMaintenanceTicketStatusCommand, MaintenanceTicketResponse>>();

        var created = await createHandler.Handle(
            new CreateMaintenanceTicketCommand(
                unit.Id.Value.ToString(),
                "Titulo Secreto Sensible",
                "Descripcion Privada Sensible",
                "GAS",
                "HIGH"),
            CancellationToken.None);
        Assert.True(created.IsSuccess);

        var quote1 = await addQuoteHandler.Handle(
            new AddMaintenanceQuoteCommand(created.Value.Id, "Proveedor Privado", 10_000m, "Nota Secreta"),
            CancellationToken.None);
        Assert.True(quote1.IsSuccess);

        var quote2 = await addQuoteHandler.Handle(
            new AddMaintenanceQuoteCommand(created.Value.Id, "Proveedor Dos", 12_000m, null),
            CancellationToken.None);
        Assert.True(quote2.IsSuccess);

        Assert.True((await decideQuoteHandler.Handle(
            new DecideMaintenanceQuoteCommand(quote1.Value.Id, "REJECTED"),
            CancellationToken.None)).IsSuccess);
        Assert.True((await decideQuoteHandler.Handle(
            new DecideMaintenanceQuoteCommand(quote2.Value.Id, "APPROVED"),
            CancellationToken.None)).IsSuccess);
        Assert.True((await updateStatusHandler.Handle(
            new UpdateMaintenanceTicketStatusCommand(created.Value.Id, "IN_PROGRESS"),
            CancellationToken.None)).IsSuccess);

        var auditLogs = logEntries.Where(entry => entry.Contains("Auditoría mantenimiento:", StringComparison.Ordinal)).ToList();
        Assert.Equal(6, auditLogs.Count);
        Assert.DoesNotContain(auditLogs, entry => entry.Contains("Titulo Secreto Sensible", StringComparison.Ordinal));
        Assert.DoesNotContain(auditLogs, entry => entry.Contains("Descripcion Privada Sensible", StringComparison.Ordinal));
        Assert.DoesNotContain(auditLogs, entry => entry.Contains("Proveedor Privado", StringComparison.Ordinal));
        Assert.DoesNotContain(auditLogs, entry => entry.Contains("Nota Secreta", StringComparison.Ordinal));
    }

    private sealed class RecordingLoggerProvider : ILoggerProvider
    {
        private readonly List<string> _entries;

        public RecordingLoggerProvider(List<string> entries)
        {
            _entries = entries;
        }

        public ILogger CreateLogger(string categoryName) => new RecordingLogger(_entries);

        public void Dispose()
        {
        }
    }

    private sealed class RecordingLogger : ILogger
    {
        private readonly List<string> _entries;

        public RecordingLogger(List<string> entries)
        {
            _entries = entries;
        }

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            _entries.Add(formatter(state, exception));
        }
    }

    private sealed class ServiceProviderDomainEventDispatcher : IDomainEventDispatcher
    {
        private readonly IServiceProvider _serviceProvider;

        public ServiceProviderDomainEventDispatcher(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public async Task DispatchAsync(
            IEnumerable<IDomainEvent> domainEvents,
            CancellationToken cancellationToken)
        {
            foreach (var domainEvent in domainEvents)
            {
                var handlerType = typeof(IDomainEventHandler<>).MakeGenericType(domainEvent.GetType());
                var handleMethod = handlerType.GetMethod(nameof(IDomainEventHandler<IDomainEvent>.Handle))!;
                foreach (var handler in _serviceProvider.GetServices(handlerType))
                {
                    if (handler is not null)
                    {
                        await (Task)handleMethod.Invoke(handler, [domainEvent, cancellationToken])!;
                    }
                }
            }
        }
    }
}
