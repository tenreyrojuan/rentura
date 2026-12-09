using Rentura.SharedKernel;

namespace Rentura.Domain.Organizations;

public static class OrganizationErrors
{
    public static readonly Error InvalidName = Error.Validation(
        "Organization.InvalidName",
        "El nombre de la organización debe tener entre 1 y 120 caracteres.");
}
