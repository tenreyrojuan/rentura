using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Rentura.Persistence;
using Rentura.Persistence.DomainEvents;
using Rentura.SharedKernel;

namespace Rentura.Application.UnitTests.Helpers;

public static class TestDbContextFactory
{
    public static RenturaDbContext Create(
        FakeTimeProvider? timeProvider = null,
        IDomainEventDispatcher? domainEventDispatcher = null)
    {
        var effectiveTimeProvider = timeProvider ?? new FakeTimeProvider(
            new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero));
        var effectiveDispatcher = domainEventDispatcher ?? new NoOpDomainEventDispatcher();

        var options = new DbContextOptionsBuilder<RenturaDbContext>()
            .UseInMemoryDatabase($"rentura-tests-{Guid.NewGuid():N}")
            .Options;

        return new RenturaDbContext(options, effectiveTimeProvider, effectiveDispatcher);
    }

    private sealed class NoOpDomainEventDispatcher : IDomainEventDispatcher
    {
        public Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }
}
