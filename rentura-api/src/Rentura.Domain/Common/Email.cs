using System.Text.RegularExpressions;
using Rentura.SharedKernel;

namespace Rentura.Domain.Common;

public sealed record Email
{
    public const int MaxLength = 254;

    private static readonly Regex EmailPattern = new(
        @"^[^\s@]+@[^\s@]+\.[^\s@]+$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private Email(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<Email> Create(string? value)
    {
        var emptyCheck = Guard.AgainstNullOrWhiteSpace(value, CommonErrors.EmailInvalid);
        if (emptyCheck.IsFailure)
        {
            return emptyCheck.Error;
        }

        var normalized = value!.Trim().ToLowerInvariant();
        var lengthOrFormatCheck = Guard.FirstFailureOrSuccess(
            Guard.Against(normalized.Length > MaxLength, CommonErrors.EmailInvalid),
            Guard.Against(!EmailPattern.IsMatch(normalized), CommonErrors.EmailInvalid));

        return lengthOrFormatCheck.IsFailure
            ? lengthOrFormatCheck.Error
            : new Email(normalized);
    }

    public override string ToString() => Value;
}
