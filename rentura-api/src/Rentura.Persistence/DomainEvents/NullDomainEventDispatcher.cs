using Rentura.SharedKernel;

namespace Rentura.Persistence.DomainEvents;

internal sealed class NullDomainEventDispatcher : IDomainEventDispatcher
{
    public static readonly NullDomainEventDispatcher Instance = new();

    private NullDomainEventDispatcher()
    {
    }

    public Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken) =>
        Task.CompletedTask;
}
