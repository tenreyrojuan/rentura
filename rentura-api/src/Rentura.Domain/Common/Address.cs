using Rentura.SharedKernel;

namespace Rentura.Domain.Common;

public sealed record Address
{
    public const int MaxStreetLength = 255;
    public const int MaxCityLength = 120;

    private Address()
    {
        Street = string.Empty;
        City = string.Empty;
    }

    private Address(string street, string city)
    {
        Street = street;
        City = city;
    }

    public string Street { get; private set; }

    public string City { get; private set; }

    public static Result<Address> Create(string? street, string? city)
    {
        var emptyCheck = Guard.FirstFailureOrSuccess(
            Guard.AgainstNullOrWhiteSpace(street, CommonErrors.AddressStreetInvalid),
            Guard.AgainstNullOrWhiteSpace(city, CommonErrors.AddressCityInvalid));

        if (emptyCheck.IsFailure)
        {
            return emptyCheck.Error;
        }

        var normalizedStreet = street!.Trim();
        var normalizedCity = city!.Trim();

        var lengthCheck = Guard.FirstFailureOrSuccess(
            Guard.AgainstOutOfRange(normalizedStreet.Length, 1, MaxStreetLength, CommonErrors.AddressStreetInvalid),
            Guard.AgainstOutOfRange(normalizedCity.Length, 1, MaxCityLength, CommonErrors.AddressCityInvalid));

        return lengthCheck.IsFailure
            ? lengthCheck.Error
            : new Address(normalizedStreet, normalizedCity);
    }

    public override string ToString() => $"{Street}, {City}";
}
