using Microsoft.EntityFrameworkCore;
using Rentura.Application.Abstractions;
using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Maintenance.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Maintenance;
using Rentura.Domain.Organizations;
using Rentura.Persistence;
using Rentura.SharedKernel;

namespace Rentura.Application.Features.Maintenance.DecideQuote;

internal sealed class DecideMaintenanceQuoteCommandHandler
    : ICommandHandler<DecideMaintenanceQuoteCommand, MaintenanceQuoteResponse>
{
    private readonly RenturaDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    public DecideMaintenanceQuoteCommandHandler(
        RenturaDbContext dbContext,
        ICurrentUser currentUser,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(currentUser);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _dbContext = dbContext;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public async Task<Result<MaintenanceQuoteResponse>> Handle(
        DecideMaintenanceQuoteCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!_currentUser.IsAuthenticated ||
            _currentUser.OrganizationId == Guid.Empty ||
            _currentUser.UserId == Guid.Empty)
        {
            return MaintenanceErrors.Unauthorized;
        }

        if (_currentUser.Role != UserRole.Owner)
        {
            return MaintenanceErrors.OwnerRequiredForQuoteDecision;
        }

        if (!MaintenanceEnumParser.TryParseSnakeCaseUpper<QuoteStatus>(command.Decision, out var decision) ||
            decision is not (QuoteStatus.Approved or QuoteStatus.Rejected))
        {
            return MaintenanceErrors.InvalidQuoteDecision;
        }

        if (command.QuoteId == Guid.Empty)
        {
            return MaintenanceTicketErrors.QuoteNotFound;
        }

        var organizationId = OrganizationId.From(_currentUser.OrganizationId);
        var quoteId = MaintenanceQuoteId.From(command.QuoteId);

        var ticket = await _dbContext.MaintenanceTickets
            .Include(candidate => candidate.Quotes)
            .SingleOrDefaultAsync(
                candidate =>
                    candidate.OrganizationId == organizationId &&
                    candidate.Quotes.Any(quote => quote.Id == quoteId),
                cancellationToken);

        if (ticket is null)
        {
            return MaintenanceTicketErrors.QuoteNotFound;
        }

        var approverId = UserId.From(_currentUser.UserId);
        var now = _timeProvider.GetUtcNow();

        var decisionResult = ticket.DecideQuote(
            quoteId,
            approved: decision == QuoteStatus.Approved,
            approverId,
            now);

        if (decisionResult.IsFailure)
        {
            return decisionResult.Error;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MaintenanceMapping.ToQuoteResponse(decisionResult.Value);
    }
}
