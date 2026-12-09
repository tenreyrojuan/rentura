using Rentura.SharedKernel;

namespace Rentura.Domain.Maintenance;

public static class MaintenanceTicketErrors
{
    public static readonly Error InvalidOrganization = Error.Validation(
        "MaintenanceTicket.InvalidOrganization",
        "La organización no es válida.");

    public static readonly Error InvalidUnit = Error.Validation(
        "MaintenanceTicket.InvalidUnit",
        "La unidad no es válida.");

    public static readonly Error InvalidCategory = Error.Validation(
        "MaintenanceTicket.InvalidCategory",
        "La categoría de mantenimiento no es válida.");

    public static readonly Error InvalidPriority = Error.Validation(
        "MaintenanceTicket.InvalidPriority",
        "La prioridad del ticket no es válida.");

    public static readonly Error InvalidTitle = Error.Validation(
        "MaintenanceTicket.InvalidTitle",
        "El título debe tener entre 1 y 120 caracteres.");

    public static readonly Error InvalidDescription = Error.Validation(
        "MaintenanceTicket.InvalidDescription",
        "La descripción debe tener entre 1 y 2000 caracteres.");

    public static readonly Error TicketClosed = Error.Conflict(
        "MaintenanceTicket.TicketClosed",
        "Ticket no encontrado o ya cerrado.");

    public static readonly Error InvalidQuoteInput = Error.Validation(
        "MaintenanceQuote.InvalidInput",
        "Indica un proveedor y un importe válido.");

    public static readonly Error QuoteNotesTooLong = Error.Validation(
        "MaintenanceQuote.NotesTooLong",
        "Las notas no pueden superar los 1.000 caracteres.");

    public static readonly Error QuoteNotFound = Error.NotFound(
        "MaintenanceQuote.NotFound",
        "No encontramos ese presupuesto en tu organización.");

    public static readonly Error QuoteAlreadyDecided = Error.Conflict(
        "MaintenanceQuote.AlreadyDecided",
        "Este presupuesto ya tiene una decisión.");

    public static readonly Error InvalidApprover = Error.Validation(
        "MaintenanceQuote.InvalidApprover",
        "El usuario aprobador no es válido.");

    public static readonly Error StatusNotAllowed = Error.Validation(
        "MaintenanceTicket.StatusNotAllowed",
        "Estado de ticket no permitido.");

    public static readonly Error TransitionNotAllowed = Error.Conflict(
        "MaintenanceTicket.TransitionNotAllowed",
        "Ese cambio de estado no está permitido.");
}
