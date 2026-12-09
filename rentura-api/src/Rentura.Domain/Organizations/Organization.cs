using Rentura.Domain.Common;
using Rentura.SharedKernel;

namespace Rentura.Domain.Organizations;

public sealed class Organization : AggregateRoot<OrganizationId>, IAuditableEntity
{
    public const int MaxNameLength = 120;

    private Organization()
    {
        Name = string.Empty;
        Slug = null!;
        DefaultLocale = CultureCode.Default;
    }

    private Organization(
        OrganizationId id,
        string name,
        Slug slug,
        CultureCode defaultLocale)
        : base(id)
    {
        Name = name;
        Slug = slug;
        DefaultLocale = defaultLocale;
    }

    public string Name { get; private set; }

    public Slug Slug { get; private set; }

    public CultureCode DefaultLocale { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static Result<Organization> Create(
        string? name,
        Slug slug,
        CultureCode? defaultLocale = null)
    {
        ArgumentNullException.ThrowIfNull(slug);

        var nameCheck = ValidateName(name);
        if (nameCheck.IsFailure)
        {
            return nameCheck.Error;
        }

        return new Organization(
            OrganizationId.New(),
            nameCheck.Value,
            slug,
            defaultLocale ?? CultureCode.Default);
    }

    public Result UpdateDetails(string? name, CultureCode? defaultLocale = null)
    {
        var nameCheck = ValidateName(name);
        if (nameCheck.IsFailure)
        {
            return nameCheck.Error;
        }

        Name = nameCheck.Value;
        if (defaultLocale is not null)
        {
            DefaultLocale = defaultLocale;
        }

        return Result.Success();
    }

    private static Result<string> ValidateName(string? name)
    {
        var emptyCheck = Guard.AgainstNullOrWhiteSpace(name, OrganizationErrors.InvalidName);
        if (emptyCheck.IsFailure)
        {
            return emptyCheck.Error;
        }

        var normalized = name!.Trim();
        var lengthCheck = Guard.AgainstOutOfRange(
            normalized.Length,
            1,
            MaxNameLength,
            OrganizationErrors.InvalidName);

        return lengthCheck.IsFailure ? lengthCheck.Error : normalized;
    }
}
