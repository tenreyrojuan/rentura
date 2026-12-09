using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Maintenance.Common;
using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Maintenance;
using Rentura.Domain.Organizations;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Maintenance.AddQuote;

internal sealed class AddMaintenanceQuoteCommandHandler
    : ICommandHandler<AddMaintenanceQuoteCommand, MaintenanceQuoteResponse>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public AddMaintenanceQuoteCommandHandler(RenturaDbContext dbContext, ICurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(currentUser);

        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<Result<MaintenanceQuoteResponse>> Handle(
        AddMaintenanceQuoteCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!_currentUser.IsAuthenticated || _currentUser.OrganizationId == Guid.Empty)
        {
            return MaintenanceErrors.Unauthorized;
        }

        if (_currentUser.Role != UserRole.Owner)
        {
            return MaintenanceErrors.OwnerRequiredForQuotes;
        }

        if (string.IsNullOrWhiteSpace(command.Vendor) ||
            command.Vendor.Trim().Length > MaintenanceQuote.MaxVendorLength ||
            !command.Amount.HasValue ||
            command.Amount.Value <= 0m)
        {
            return MaintenanceTicketErrors.InvalidQuoteInput;
        }

        if (!string.IsNullOrWhiteSpace(command.Notes) &&
            command.Notes.Trim().Length > MaintenanceQuote.MaxNotesLength)
        {
            return MaintenanceTicketErrors.QuoteNotesTooLong;
        }

        var moneyResult = Money.Create(command.Amount.Value);
        if (moneyResult.IsFailure || moneyResult.Value.Amount <= 0m)
        {
            return MaintenanceTicketErrors.InvalidQuoteInput;
        }

        if (command.TicketId == Guid.Empty)
        {
            return MaintenanceErrors.TicketNotFoundOrClosed;
        }

        var organizationId = OrganizationId.From(_currentUser.OrganizationId);
        var ticketId = MaintenanceTicketId.From(command.TicketId);

        var ticket = await _dbContext.MaintenanceTickets
            .Include(candidate => candidate.Quotes)
            .SingleOrDefaultAsync(
                candidate => candidate.Id == ticketId && candidate.OrganizationId == organizationId,
                cancellationToken);

        if (ticket is null)
        {
            return MaintenanceErrors.TicketNotFoundOrClosed;
        }

        var quoteResult = ticket.AddQuote(command.Vendor, moneyResult.Value, command.Notes);
        if (quoteResult.IsFailure)
        {
            return quoteResult.Error;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MaintenanceMapping.ToQuoteResponse(quoteResult.Value);
    }
}
