using System.Reflection;

namespace Rentura.Domain;

public static class DomainAssemblyReference
{
    public static Assembly Assembly => typeof(DomainAssemblyReference).Assembly;
}
