using System.Reflection;
using Rentura.Domain;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Architecture.Tests;

public sealed class LayerDependencyTests
{
    private static readonly Assembly SharedKernelAssembly = typeof(Result).Assembly;
    private static readonly Assembly DomainAssembly = typeof(DomainAssemblyReference).Assembly;
    private static readonly Assembly PersistenceAssembly = typeof(RenturaDbContext).Assembly;
    private static readonly Assembly ApplicationAssembly =
        typeof(Rentura.Application.DependencyInjection).Assembly;
    private static readonly Assembly InfrastructureAssembly =
        typeof(Rentura.Infrastructure.DependencyInjection).Assembly;

    [Fact]
    public void SharedKernel_ShouldNotDependOnRenturaOrFrameworkPackages()
    {
        var referencedNames = GetReferencedAssemblyNames(SharedKernelAssembly);

        Assert.DoesNotContain(referencedNames, name =>
            name.StartsWith("Rentura.", StringComparison.Ordinal));
        Assert.DoesNotContain(referencedNames, name =>
            name.Contains("EntityFrameworkCore", StringComparison.Ordinal));
        Assert.DoesNotContain(referencedNames, name =>
            name.Contains("AspNetCore", StringComparison.Ordinal));
    }

    [Fact]
    public void Domain_ShouldNotReferenceEntityFrameworkCoreAspNetCoreOrOuterLayers()
    {
        var referencedNames = GetReferencedAssemblyNames(DomainAssembly);

        Assert.DoesNotContain(referencedNames, name =>
            name.Contains("EntityFrameworkCore", StringComparison.Ordinal));
        Assert.DoesNotContain(referencedNames, name =>
            name.Contains("AspNetCore", StringComparison.Ordinal));
        Assert.DoesNotContain(referencedNames, name =>
            name is "Rentura.Persistence" or "Rentura.Application" or "Rentura.Infrastructure" or "Rentura.Api");
    }

    [Fact]
    public void Persistence_ShouldNotReferenceApplicationInfrastructureOrApi()
    {
        var referencedNames = GetReferencedAssemblyNames(PersistenceAssembly);

        Assert.DoesNotContain(referencedNames, name =>
            name is "Rentura.Application" or "Rentura.Infrastructure" or "Rentura.Api");
    }

    [Fact]
    public void Application_ShouldNotReferenceInfrastructureOrApi()
    {
        var referencedNames = GetReferencedAssemblyNames(ApplicationAssembly);

        Assert.DoesNotContain(referencedNames, name =>
            name is "Rentura.Infrastructure" or "Rentura.Api");
    }

    [Fact]
    public void Infrastructure_ShouldNotReferenceApi()
    {
        var referencedNames = GetReferencedAssemblyNames(InfrastructureAssembly);

        Assert.DoesNotContain(referencedNames, name => name == "Rentura.Api");
    }

    private static string[] GetReferencedAssemblyNames(Assembly assembly) =>
        assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name ?? string.Empty)
            .ToArray();
}
