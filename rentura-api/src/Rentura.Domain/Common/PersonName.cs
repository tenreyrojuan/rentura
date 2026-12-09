using Rentura.SharedKernel;

namespace Rentura.Domain.Common;

public sealed record PersonName
{
    public const int MinLength = 2;
    public const int MaxLength = 120;

    private PersonName(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<PersonName> Create(string? value)
    {
        var emptyCheck = Guard.AgainstNullOrWhiteSpace(value, CommonErrors.PersonNameInvalid);
        if (emptyCheck.IsFailure)
        {
            return emptyCheck.Error;
        }

        var normalized = value!.Trim();
        var lengthCheck = Guard.AgainstOutOfRange(
            normalized.Length,
            MinLength,
            MaxLength,
            CommonErrors.PersonNameInvalid);

        return lengthCheck.IsFailure
            ? lengthCheck.Error
            : new PersonName(normalized);
    }

    public override string ToString() => Value;
}
