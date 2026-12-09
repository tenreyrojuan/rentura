using Rentura.Domain.Common;
using Rentura.Domain.Organizations;
using Rentura.SharedKernel;

namespace Rentura.Domain.Properties;

public sealed class Property : AggregateRoot<PropertyId>, IAuditableEntity
{
    public const int MaxNameLength = 120;

    private readonly List<Unit> _units = [];

    private Property()
    {
        Name = string.Empty;
        Address = null!;
    }

    private Property(
        PropertyId id,
        OrganizationId organizationId,
        string name,
        Address address,
        PropertyStatus status)
        : base(id)
    {
        OrganizationId = organizationId;
        Name = name;
        Address = address;
        Status = status;
    }

    public OrganizationId OrganizationId { get; private set; }

    public string Name { get; private set; }

    public Address Address { get; private set; }

    public PropertyStatus Status { get; private set; }

    public IReadOnlyCollection<Unit> Units => _units.AsReadOnly();

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static Result<Property> Create(
        OrganizationId organizationId,
        string? name,
        Address address)
    {
        ArgumentNullException.ThrowIfNull(address);

        if (organizationId == default)
        {
            return PropertyErrors.InvalidOrganization;
        }

        var nameCheck = ValidateName(name);
        if (nameCheck.IsFailure)
        {
            return nameCheck.Error;
        }

        return new Property(
            PropertyId.New(),
            organizationId,
            nameCheck.Value,
            address with { },
            PropertyStatus.Active);
    }

    public static Result<string> ValidateName(string? name)
    {
        var emptyCheck = Guard.AgainstNullOrWhiteSpace(name, PropertyErrors.InvalidName);
        if (emptyCheck.IsFailure)
        {
            return emptyCheck.Error;
        }

        var normalized = name!.Trim();
        var lengthCheck = Guard.AgainstOutOfRange(
            normalized.Length,
            1,
            MaxNameLength,
            PropertyErrors.InvalidName);

        return lengthCheck.IsFailure ? lengthCheck.Error : normalized;
    }

    public Result UpdateDetails(string? name, Address? address)
    {
        if (name is null && address is null)
        {
            return PropertyErrors.NothingToUpdate;
        }

        if (name is not null)
        {
            var nameCheck = ValidateName(name);
            if (nameCheck.IsFailure)
            {
                return nameCheck.Error;
            }

            Name = nameCheck.Value;
        }

        if (address is not null)
        {
            Address = address with { };
        }

        return Result.Success();
    }

    public Result Activate()
    {
        Status = PropertyStatus.Active;
        return Result.Success();
    }

    public Result Archive(bool hasActiveLeases)
    {
        if (hasActiveLeases)
        {
            return PropertyErrors.CannotArchiveWithActiveLeases;
        }

        Status = PropertyStatus.Inactive;
        return Result.Success();
    }

    public Result<Unit> AddUnit(string? number, Money monthlyRent)
    {
        ArgumentNullException.ThrowIfNull(monthlyRent);

        if (Status != PropertyStatus.Active)
        {
            return PropertyErrors.ArchivedCannotAddUnits;
        }

        var numberCheck = Unit.ValidateNumber(number);
        if (numberCheck.IsFailure)
        {
            return numberCheck.Error;
        }

        if (_units.Any(u => string.Equals(u.Number, numberCheck.Value, StringComparison.Ordinal)))
        {
            return PropertyErrors.DuplicateUnitNumber;
        }

        var unitResult = Unit.Create(Id, numberCheck.Value, monthlyRent);
        if (unitResult.IsFailure)
        {
            return unitResult.Error;
        }

        _units.Add(unitResult.Value);
        return unitResult.Value;
    }

    public Result<Unit> UpdateUnit(
        UnitId unitId,
        string? number,
        Money? monthlyRent,
        UnitStatus? status,
        bool hasActiveLeases,
        bool hasOpenTickets)
    {
        if (number is null && monthlyRent is null && !status.HasValue)
        {
            return PropertyErrors.NothingToUpdate;
        }

        var unit = _units.FirstOrDefault(u => u.Id == unitId);
        if (unit is null)
        {
            return PropertyErrors.UnitNotFound;
        }

        if (number is not null)
        {
            var numberCheck = Unit.ValidateNumber(number);
            if (numberCheck.IsFailure)
            {
                return numberCheck.Error;
            }

            var duplicate = _units.Any(u =>
                u.Id != unitId &&
                string.Equals(u.Number, numberCheck.Value, StringComparison.Ordinal));

            if (duplicate)
            {
                return PropertyErrors.DuplicateUnitNumber;
            }
        }

        if (status.HasValue)
        {
            var statusResult = unit.ChangeStatus(status.Value, hasActiveLeases, hasOpenTickets);
            if (statusResult.IsFailure)
            {
                return statusResult.Error;
            }
        }

        var detailsResult = unit.UpdateDetails(number, monthlyRent);
        return detailsResult.IsFailure ? detailsResult.Error : unit;
    }

    public Result<Unit> ArchiveUnit(UnitId unitId, bool hasActiveLeases, bool hasOpenTickets) =>
        UpdateUnit(unitId, null, null, UnitStatus.Inactive, hasActiveLeases, hasOpenTickets);

    public Result MarkUnitOccupied(UnitId unitId)
    {
        if (Status != PropertyStatus.Active)
        {
            return PropertyErrors.ArchivedCannotAddUnits;
        }

        var unit = _units.FirstOrDefault(u => u.Id == unitId);
        if (unit is null)
        {
            return PropertyErrors.UnitNotFound;
        }

        return unit.MarkOccupied();
    }

    public Result ReleaseUnit(UnitId unitId)
    {
        var unit = _units.FirstOrDefault(u => u.Id == unitId);
        if (unit is null)
        {
            return PropertyErrors.UnitNotFound;
        }

        unit.Release();
        return Result.Success();
    }
}
