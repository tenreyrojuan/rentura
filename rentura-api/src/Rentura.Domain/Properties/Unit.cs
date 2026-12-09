using Rentura.Domain.Common;
using Rentura.SharedKernel;

namespace Rentura.Domain.Properties;

public sealed class Unit : Entity<UnitId>
{
    public const int MaxNumberLength = 30;

    private Unit()
    {
        Number = string.Empty;
        MonthlyRent = Money.Zero();
    }

    private Unit(
        UnitId id,
        PropertyId propertyId,
        string number,
        Money monthlyRent,
        UnitStatus status)
        : base(id)
    {
        PropertyId = propertyId;
        Number = number;
        MonthlyRent = monthlyRent;
        Status = status;
    }

    public PropertyId PropertyId { get; private set; }

    public string Number { get; private set; }

    public Money MonthlyRent { get; private set; }

    public UnitStatus Status { get; private set; }

    public static Result<string> ValidateNumber(string? number)
    {
        var emptyCheck = Guard.AgainstNullOrWhiteSpace(number, PropertyErrors.InvalidUnitNumber);
        if (emptyCheck.IsFailure)
        {
            return emptyCheck.Error;
        }

        var normalized = number!.Trim();
        var lengthCheck = Guard.AgainstOutOfRange(
            normalized.Length,
            1,
            MaxNumberLength,
            PropertyErrors.InvalidUnitNumber);

        return lengthCheck.IsFailure ? lengthCheck.Error : normalized;
    }

    internal static Result<Unit> Create(PropertyId propertyId, string? number, Money monthlyRent)
    {
        ArgumentNullException.ThrowIfNull(monthlyRent);

        var numberCheck = ValidateNumber(number);
        if (numberCheck.IsFailure)
        {
            return numberCheck.Error;
        }

        if (monthlyRent.Amount <= 0m)
        {
            return PropertyErrors.InvalidMonthlyRent;
        }

        return new Unit(
            UnitId.New(),
            propertyId,
            numberCheck.Value,
            monthlyRent with { },
            UnitStatus.Available);
    }

    internal Result UpdateDetails(string? number, Money? monthlyRent)
    {
        if (number is not null)
        {
            var numberCheck = ValidateNumber(number);
            if (numberCheck.IsFailure)
            {
                return numberCheck.Error;
            }

            Number = numberCheck.Value;
        }

        if (monthlyRent is not null)
        {
            if (monthlyRent.Amount <= 0m)
            {
                return PropertyErrors.InvalidMonthlyRent;
            }

            MonthlyRent = monthlyRent with { };
        }

        return Result.Success();
    }

    internal Result ChangeStatus(UnitStatus status, bool hasActiveLeases, bool hasOpenTickets)
    {
        if (status is not (UnitStatus.Available or UnitStatus.Maintenance or UnitStatus.Inactive))
        {
            return PropertyErrors.CannotAssignOccupiedDirectly;
        }

        if (hasActiveLeases)
        {
            return PropertyErrors.CannotChangeUnitStatusWithActiveLeases;
        }

        if (hasOpenTickets)
        {
            return PropertyErrors.CannotChangeUnitStatusWithOpenTickets;
        }

        Status = status;
        return Result.Success();
    }

    internal Result MarkOccupied()
    {
        if (Status == UnitStatus.Inactive)
        {
            return PropertyErrors.UnitInactiveCannotBeOccupied;
        }

        Status = UnitStatus.Occupied;
        return Result.Success();
    }

    internal void Release()
    {
        if (Status == UnitStatus.Occupied)
        {
            Status = UnitStatus.Available;
        }
    }
}
