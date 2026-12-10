namespace Rentura.Infrastructure.Options;

public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public bool Enabled { get; set; }

    public bool AllowInNonDevelopment { get; set; }

    public string OrganizationName { get; set; } = "Rentura Demo";

    public string OwnerEmail { get; set; } = "propietario@rentura.local";

    public string OwnerPassword { get; set; } = string.Empty;

    public string TenantEmail { get; set; } = "inquilino@rentura.local";

    public string TenantPassword { get; set; } = string.Empty;
}
