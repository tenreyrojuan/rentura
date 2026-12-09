using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Rentura.SharedKernel;

namespace Rentura.Persistence.DomainEvents;

internal sealed class DomainEventDispatcher : IDomainEventDispatcher
{
    private static readonly ConcurrentDictionary<Type, HandlerWrapper> WrapperCache = new();

    private readonly IServiceProvider _serviceProvider;

    public DomainEventDispatcher(IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        _serviceProvider = serviceProvider;
    }

    public async Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvents);

        foreach (var domainEvent in domainEvents)
        {
            var wrapper = WrapperCache.GetOrAdd(domainEvent.GetType(), CreateWrapper);
            await wrapper.HandleAsync(domainEvent, _serviceProvider, cancellationToken);
        }
    }

    private static HandlerWrapper CreateWrapper(Type eventType)
    {
        var wrapperType = typeof(HandlerWrapper<>).MakeGenericType(eventType);
        return (HandlerWrapper)(Activator.CreateInstance(wrapperType)
            ?? throw new InvalidOperationException($"No se pudo crear el despachador para '{eventType.Name}'."));
    }

    private abstract class HandlerWrapper
    {
        public abstract Task HandleAsync(
            IDomainEvent domainEvent,
            IServiceProvider serviceProvider,
            CancellationToken cancellationToken);
    }

    private sealed class HandlerWrapper<TEvent> : HandlerWrapper
        where TEvent : IDomainEvent
    {
        public override async Task HandleAsync(
            IDomainEvent domainEvent,
            IServiceProvider serviceProvider,
            CancellationToken cancellationToken)
        {
            var handlers = serviceProvider.GetServices<IDomainEventHandler<TEvent>>();

            foreach (var handler in handlers)
            {
                await handler.Handle((TEvent)domainEvent, cancellationToken);
            }
        }
    }
}
