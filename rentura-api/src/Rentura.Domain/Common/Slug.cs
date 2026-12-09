using System.Text.RegularExpressions;
using Rentura.SharedKernel;

namespace Rentura.Domain.Common;

public sealed record Slug
{
    public const int MinLength = 2;
    public const int MaxLength = 100;

    private static readonly Regex SlugPattern = new(
        "^[a-z0-9]+(?:-[a-z0-9]+)*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private Slug(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<Slug> Create(string? value)
    {
        var emptyCheck = Guard.AgainstNullOrWhiteSpace(value, CommonErrors.SlugInvalid);
        if (emptyCheck.IsFailure)
        {
            return emptyCheck.Error;
        }

        var normalized = value!.Trim().ToLowerInvariant();
        var validation = Guard.FirstFailureOrSuccess(
            Guard.AgainstOutOfRange(normalized.Length, MinLength, MaxLength, CommonErrors.SlugInvalid),
            Guard.Against(!SlugPattern.IsMatch(normalized), CommonErrors.SlugInvalid));

        return validation.IsFailure
            ? validation.Error
            : new Slug(normalized);
    }

    public override string ToString() => Value;
}
