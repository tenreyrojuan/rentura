using Rentura.SharedKernel;

namespace Rentura.Domain.Properties;

public static class PropertyErrors
{
    public static readonly Error NotFound = Error.NotFound(
        "Property.NotFound",
        "No encontramos esta propiedad.");

    public static readonly Error InvalidCreateDetails = Error.Validation(
        "Property.InvalidDetails",
        "Completa nombre, dirección y ciudad con valores válidos.");

    public static readonly Error InvalidOrganization = Error.Validation(
        "Property.InvalidOrganization",
        "La organización no es válida.");

    public static readonly Error InvalidName = Error.Validation(
        "Property.InvalidName",
        "El nombre debe tener entre 1 y 120 caracteres.");

    public static readonly Error InvalidStatus = Error.Validation(
        "Property.InvalidStatus",
        "Estado de propiedad inválido.");

    public static readonly Error NothingToUpdate = Error.Validation(
        "Property.NothingToUpdate",
        "Indica al menos un campo para actualizar.");

    public static readonly Error CannotArchiveWithActiveLeases = Error.Conflict(
        "Property.CannotArchiveWithActiveLeases",
        "No se puede archivar una propiedad con contratos vigentes.");

    public static readonly Error ArchivedCannotAddUnits = Error.NotFound(
        "Property.ArchivedCannotAddUnits",
        "La propiedad no existe o está archivada.");

    public static readonly Error InvalidUnitNumber = Error.Validation(
        "Unit.InvalidNumber",
        "El número de unidad debe tener entre 1 y 30 caracteres.");

    public static readonly Error InvalidMonthlyRent = Error.Validation(
        "Unit.InvalidMonthlyRent",
        "El alquiler mensual debe ser mayor a cero.");

    public static readonly Error DuplicateUnitNumber = Error.Conflict(
        "Unit.DuplicateNumber",
        "Ya existe una unidad con ese número en esta propiedad.");

    public static readonly Error UnitNotFound = Error.NotFound(
        "Unit.NotFound",
        "No encontramos esta unidad.");

    public static readonly Error CannotAssignOccupiedDirectly = Error.Validation(
        "Unit.CannotAssignOccupiedDirectly",
        "El estado “ocupada” se gestiona con contratos vigentes.");

    public static readonly Error CannotChangeUnitStatusWithActiveLeases = Error.Conflict(
        "Unit.CannotChangeStatusWithActiveLeases",
        "No se puede cambiar el estado de una unidad con contrato vigente.");

    public static readonly Error CannotChangeUnitStatusWithOpenTickets = Error.Conflict(
        "Unit.CannotChangeStatusWithOpenTickets",
        "Resuelve o cancela los tickets abiertos antes de archivar la unidad.");

    public static readonly Error UnitInactiveCannotBeOccupied = Error.Conflict(
        "Unit.InactiveCannotBeOccupied",
        "No se puede ocupar una unidad archivada.");
}
