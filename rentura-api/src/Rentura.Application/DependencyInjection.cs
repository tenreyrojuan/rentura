using Microsoft.Extensions.DependencyInjection;
using Rentura.Application.Abstractions.Messaging;
using Rentura.SharedKernel;

namespace Rentura.Application;

public static class DependencyInjection
{
    private static readonly Type[] DecoratorDefinitions =
    [
        typeof(LoggingCommandHandlerDecorator<>),
        typeof(LoggingCommandHandlerDecorator<,>),
        typeof(LoggingQueryHandlerDecorator<,>),
    ];

    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.Scan(scan => scan
            .FromAssemblyOf<ICommand>()
            .AddClasses(
                classes => classes
                    .AssignableTo(typeof(ICommandHandler<>))
                    .Where(IsConcreteNonDecorator),
                publicOnly: false)
            .AsImplementedInterfaces()
            .WithScopedLifetime()
            .AddClasses(
                classes => classes
                    .AssignableTo(typeof(ICommandHandler<,>))
                    .Where(IsConcreteNonDecorator),
                publicOnly: false)
            .AsImplementedInterfaces()
            .WithScopedLifetime()
            .AddClasses(
                classes => classes
                    .AssignableTo(typeof(IQueryHandler<,>))
                    .Where(IsConcreteNonDecorator),
                publicOnly: false)
            .AsImplementedInterfaces()
            .WithScopedLifetime()
            .AddClasses(
                classes => classes
                    .AssignableTo(typeof(IDomainEventHandler<>))
                    .Where(type => !type.IsGenericTypeDefinition),
                publicOnly: false)
            .AsImplementedInterfaces()
            .WithScopedLifetime());

        ApplyLoggingDecorators(services);

        return services;
    }

    internal static void ApplyLoggingDecorators(IServiceCollection services)
    {
        TryDecorateOpenGeneric(services, typeof(ICommandHandler<>), typeof(LoggingCommandHandlerDecorator<>));
        TryDecorateOpenGeneric(services, typeof(ICommandHandler<,>), typeof(LoggingCommandHandlerDecorator<,>));
        TryDecorateOpenGeneric(services, typeof(IQueryHandler<,>), typeof(LoggingQueryHandlerDecorator<,>));
    }

    private static bool IsConcreteNonDecorator(Type type)
    {
        if (!type.IsClass || type.IsAbstract || type.IsGenericTypeDefinition)
        {
            return false;
        }

        return !DecoratorDefinitions.Contains(type);
    }

    private static void TryDecorateOpenGeneric(
        IServiceCollection services,
        Type serviceTypeDefinition,
        Type decoratorTypeDefinition)
    {
        var hasRegisteredService = services.Any(descriptor =>
            descriptor.ServiceType == serviceTypeDefinition ||
            (descriptor.ServiceType.IsGenericType &&
             descriptor.ServiceType.GetGenericTypeDefinition() == serviceTypeDefinition));

        if (hasRegisteredService)
        {
            services.Decorate(serviceTypeDefinition, decoratorTypeDefinition);
        }
    }
}
