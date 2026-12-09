using Rentura.SharedKernel;

namespace Rentura.Application.Features.Maintenance.Common;

public static class MaintenanceErrors
{
    public static readonly Error Unauthorized = Error.Unauthorized(
        "Maintenance.Unauthorized",
        "Inicia sesión para continuar.");

    public static readonly Error InvalidTicketInput = Error.Validation(
        "MaintenanceTicket.InvalidInput",
        "Completa unidad, título, descripción, categoría y prioridad con valores válidos.");

    public static readonly Error UnitAccessForbidden = Error.Forbidden(
        "MaintenanceTicket.UnitAccessForbidden",
        "No tienes acceso para crear solicitudes en esa unidad.");

    public static readonly Error OwnerRequiredForQuotes = Error.Forbidden(
        "MaintenanceQuote.OwnerRequired",
        "Solo el propietario puede gestionar presupuestos.");

    public static readonly Error TicketNotFoundOrClosed = Error.NotFound(
        "MaintenanceTicket.NotFoundOrClosed",
        "Ticket no encontrado o ya cerrado.");

    public static readonly Error OwnerRequiredForQuoteDecision = Error.Forbidden(
        "MaintenanceQuote.OwnerRequiredForDecision",
        "Solo el propietario puede decidir un presupuesto.");

    public static readonly Error InvalidQuoteDecision = Error.Validation(
        "MaintenanceQuote.InvalidDecision",
        "La decisión debe ser aprobar o rechazar el presupuesto.");

    public static readonly Error OwnerRequiredForStatusChange = Error.Forbidden(
        "MaintenanceTicket.OwnerRequiredForStatus",
        "Solo el propietario puede cambiar el estado del ticket.");

    public static readonly Error TicketNotFound = Error.NotFound(
        "MaintenanceTicket.NotFound",
        "No encontramos el ticket en tu organización.");
}
