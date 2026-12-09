using Microsoft.EntityFrameworkCore;
using Rentura.Domain.Maintenance;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;
using Rentura.Persistence;

namespace Rentura.Application.Features.Maintenance.Common;

internal static class MaintenanceMapping
{
    public static MaintenanceQuoteResponse ToQuoteResponse(MaintenanceQuote quote) =>
        new(
            quote.Id,
            quote.TicketId,
            quote.Vendor,
            quote.Amount.Amount,
            quote.Notes,
            quote.Status,
            quote.CreatedAt,
            quote.ApprovedAt);

    public static MaintenanceTicketResponse ToTicketResponse(
        MaintenanceTicket ticket,
        RequestableUnitResponse unit) =>
        new(
            ticket.Id,
            ticket.Title,
            ticket.Description,
            ticket.Category,
            ticket.Priority,
            ticket.Status,
            ticket.CreatedAt,
            ticket.UpdatedAt,
            unit,
            ticket.Quotes
                .OrderByDescending(quote => quote.CreatedAt)
                .Select(ToQuoteResponse)
                .ToList());

    public static async Task<RequestableUnitResponse?> FindUnitAsync(
        RenturaDbContext dbContext,
        OrganizationId organizationId,
        UnitId unitId,
        CancellationToken cancellationToken)
    {
        var row = await (
            from unit in dbContext.Units.AsNoTracking()
            join property in dbContext.Properties.AsNoTracking()
                on unit.PropertyId equals property.Id
            where unit.Id == unitId && property.OrganizationId == organizationId
            select new
            {
                unit.Id,
                unit.Number,
                PropertyName = property.Name,
            })
            .SingleOrDefaultAsync(cancellationToken);

        return row is null
            ? null
            : new RequestableUnitResponse(row.Id, row.Number, row.PropertyName);
    }
}
