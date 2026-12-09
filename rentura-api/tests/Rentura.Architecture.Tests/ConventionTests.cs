using System.Reflection;
using Rentura.Api.Endpoints;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Domain;
using Rentura.SharedKernel;

namespace Rentura.Architecture.Tests;

public sealed class ConventionTests
{
    private static readonly Assembly SharedKernelAssembly = typeof(Result).Assembly;
    private static readonly Assembly DomainAssembly = typeof(DomainAssemblyReference).Assembly;
    private static readonly Assembly ApplicationAssembly =
        typeof(Rentura.Application.DependencyInjection).Assembly;
    private static readonly Assembly ApiAssembly = typeof(Program).Assembly;

    private static readonly Type[] HandlerInterfaces =
    [
        typeof(ICommandHandler<>),
        typeof(ICommandHandler<,>),
        typeof(IQueryHandler<,>),
    ];

    [Fact]
    public void CommandAndQueryHandlers_ShouldBeNonPublicAndSealed()
    {
        var handlerTypes = ApplicationAssembly
            .GetTypes()
            .Where(type => type.IsClass && !type.IsAbstract)
            .Where(type => ImplementsOpenGenericInterface(type, HandlerInterfaces))
            .ToList();

        Assert.NotEmpty(handlerTypes);

        foreach (var handlerType in handlerTypes)
        {
            Assert.False(
                handlerType.IsPublic,
                $"El handler '{handlerType.FullName}' no debe ser público (usar internal sealed).");
            Assert.True(
                handlerType.IsSealed,
                $"El handler '{handlerType.FullName}' debe ser sealed.");
        }
    }

    [Fact]
    public void DomainEventHandlers_ShouldBeNonPublicAndSealed()
    {
        var eventHandlerTypes = ApplicationAssembly
            .GetTypes()
            .Where(type => type.IsClass && !type.IsAbstract)
            .Where(type => ImplementsOpenGenericInterface(type, [typeof(IDomainEventHandler<>)]))
            .ToList();

        foreach (var eventHandlerType in eventHandlerTypes)
        {
            Assert.False(
                eventHandlerType.IsPublic,
                $"El domain event handler '{eventHandlerType.FullName}' no debe ser público.");
            Assert.True(
                eventHandlerType.IsSealed,
                $"El domain event handler '{eventHandlerType.FullName}' debe ser sealed.");
        }
    }

    [Fact]
    public void ApiEndpoints_ShouldBeNonPublicAndSealed()
    {
        var endpointTypes = ApiAssembly
            .GetTypes()
            .Where(type => type.IsClass && !type.IsAbstract && typeof(IEndpoint).IsAssignableFrom(type))
            .ToList();

        foreach (var endpointType in endpointTypes)
        {
            Assert.False(
                endpointType.IsPublic,
                $"El endpoint '{endpointType.FullName}' no debe ser público.");
            Assert.True(
                endpointType.IsSealed,
                $"El endpoint '{endpointType.FullName}' debe ser sealed.");
        }
    }

    [Fact]
    public void Entities_ShouldNotHavePublicPropertySetters()
    {
        var entityTypes = new[] { SharedKernelAssembly, DomainAssembly }
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.IsClass && IsOrInheritsFromEntity(type))
            .ToList();

        Assert.NotEmpty(entityTypes);

        foreach (var entityType in entityTypes)
        {
            var properties = entityType.GetProperties(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            foreach (var property in properties)
            {
                Assert.False(
                    property.SetMethod?.IsPublic == true,
                    $"La propiedad '{entityType.Name}.{property.Name}' no debe tener setter público.");
            }
        }
    }

    private static bool ImplementsOpenGenericInterface(Type type, Type[] openGenericInterfaces) =>
        type.GetInterfaces()
            .Any(iface =>
                iface.IsGenericType &&
                openGenericInterfaces.Contains(iface.GetGenericTypeDefinition()));

    private static bool IsOrInheritsFromEntity(Type type)
    {
        var current = (Type?)type;
        while (current is not null)
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(Entity<>))
            {
                return true;
            }

            current = current.BaseType;
        }

        return false;
    }
}
