using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Maintenance.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Maintenance;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Maintenance.GetTickets;

internal sealed class GetMaintenanceTicketsQueryHandler
    : IQueryHandler<GetMaintenanceTicketsQuery, MaintenanceTicketsResponse>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public GetMaintenanceTicketsQueryHandler(RenturaDbContext dbContext, ICurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(currentUser);

        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<Result<MaintenanceTicketsResponse>> Handle(
        GetMaintenanceTicketsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!_currentUser.IsAuthenticated ||
            _currentUser.OrganizationId == Guid.Empty ||
            _currentUser.Role is not (UserRole.Owner or UserRole.Tenant) ||
            (_currentUser.Role == UserRole.Tenant && _currentUser.UserId == Guid.Empty))
        {
            return MaintenanceErrors.Unauthorized;
        }

        var organizationId = OrganizationId.From(_currentUser.OrganizationId);
        var userId = UserId.From(_currentUser.UserId);
        var isTenant = _currentUser.Role == UserRole.Tenant;

        var requestableUnits = await LoadRequestableUnitsAsync(
            organizationId,
            userId,
            isTenant,
            cancellationToken);

        var tickets = await LoadTicketsAsync(
            organizationId,
            userId,
            isTenant,
            cancellationToken);

        return new MaintenanceTicketsResponse(tickets, requestableUnits);
    }

    private async Task<IReadOnlyList<RequestableUnitResponse>> LoadRequestableUnitsAsync(
        OrganizationId organizationId,
        UserId userId,
        bool isTenant,
        CancellationToken cancellationToken)
    {
        IReadOnlyCollection<UnitId>? activeUnitIds = null;
        if (isTenant)
        {
            activeUnitIds = await _dbContext.Leases
                .AsNoTracking()
                .Where(lease =>
                    lease.OrganizationId == organizationId &&
                    lease.TenantId == userId &&
                    lease.Status == LeaseStatus.Active)
                .Select(lease => lease.UnitId)
                .Distinct()
                .ToListAsync(cancellationToken);

            if (activeUnitIds.Count == 0)
            {
                return [];
            }
        }

        var unitsQuery =
            from unit in _dbContext.Units.AsNoTracking()
            join property in _dbContext.Properties.AsNoTracking()
                on unit.PropertyId equals property.Id
            where property.OrganizationId == organizationId
            select new
            {
                unit.Id,
                unit.Number,
                PropertyName = property.Name,
            };

        if (activeUnitIds is not null)
        {
            unitsQuery = unitsQuery.Where(unit => activeUnitIds.Contains(unit.Id));
        }

        var rows = await unitsQuery
            .OrderBy(unit => unit.PropertyName)
            .ThenBy(unit => unit.Number)
            .ToListAsync(cancellationToken);

        return rows
            .Select(unit => new RequestableUnitResponse(unit.Id, unit.Number, unit.PropertyName))
            .ToList();
    }

    private async Task<IReadOnlyList<MaintenanceTicketResponse>> LoadTicketsAsync(
        OrganizationId organizationId,
        UserId userId,
        bool isTenant,
        CancellationToken cancellationToken)
    {
        var ticketsQuery =
            from ticket in _dbContext.MaintenanceTickets.AsNoTracking()
            join unit in _dbContext.Units.AsNoTracking()
                on ticket.UnitId equals unit.Id
            join property in _dbContext.Properties.AsNoTracking()
                on unit.PropertyId equals property.Id
            where ticket.OrganizationId == organizationId &&
                  property.OrganizationId == organizationId
            select new
            {
                ticket.Id,
                ticket.ReportedById,
                ticket.Title,
                ticket.Description,
                ticket.Category,
                ticket.Priority,
                ticket.Status,
                ticket.CreatedAt,
                ticket.UpdatedAt,
                UnitId = unit.Id,
                UnitNumber = unit.Number,
                PropertyName = property.Name,
            };

        if (isTenant)
        {
            ticketsQuery = ticketsQuery.Where(row => row.ReportedById == userId);
        }

        var ticketRows = await ticketsQuery
            .OrderByDescending(row =>
                row.Priority == TicketPriority.Emergency ? 4 :
                row.Priority == TicketPriority.High ? 3 :
                row.Priority == TicketPriority.Normal ? 2 :
                1)
            .ThenByDescending(row => row.UpdatedAt)
            .ToListAsync(cancellationToken);

        if (ticketRows.Count == 0)
        {
            return [];
        }

        var ticketIds = ticketRows.Select(row => row.Id).ToList();

        var quoteRows = await _dbContext.MaintenanceQuotes
            .AsNoTracking()
            .Where(quote => ticketIds.Contains(quote.TicketId))
            .OrderByDescending(quote => quote.CreatedAt)
            .Select(quote => new
            {
                quote.Id,
                quote.TicketId,
                quote.Vendor,
                Amount = quote.Amount.Amount,
                quote.Notes,
                quote.Status,
                quote.CreatedAt,
                quote.ApprovedAt,
            })
            .ToListAsync(cancellationToken);

        var quotesByTicketId = quoteRows
            .Select(quote => new MaintenanceQuoteResponse(
                quote.Id,
                quote.TicketId,
                quote.Vendor,
                quote.Amount,
                quote.Notes,
                quote.Status,
                quote.CreatedAt,
                quote.ApprovedAt))
            .ToLookup(quote => quote.TicketId);

        return ticketRows
            .Select(row => new MaintenanceTicketResponse(
                row.Id,
                row.Title,
                row.Description,
                row.Category,
                row.Priority,
                row.Status,
                row.CreatedAt,
                row.UpdatedAt,
                new RequestableUnitResponse(row.UnitId, row.UnitNumber, row.PropertyName),
                quotesByTicketId[(Guid)row.Id].ToList()))
            .ToList();
    }
}
