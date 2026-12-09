using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Maintenance.Events;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;
using Rentura.SharedKernel;

namespace Rentura.Domain.Maintenance;

public sealed class MaintenanceTicket : AggregateRoot<MaintenanceTicketId>, IAuditableEntity
{
    public const int MaxTitleLength = 120;
    public const int MaxDescriptionLength = 2000;

    private static readonly Dictionary<TicketStatus, TicketStatus[]> AllowedTransitions = new()
    {
        [TicketStatus.Open] = [TicketStatus.InProgress, TicketStatus.WaitingQuote, TicketStatus.Cancelled],
        [TicketStatus.InProgress] = [TicketStatus.WaitingQuote, TicketStatus.Resolved, TicketStatus.Cancelled],
        [TicketStatus.WaitingQuote] = [TicketStatus.InProgress, TicketStatus.Cancelled],
        [TicketStatus.Approved] = [TicketStatus.InProgress, TicketStatus.Cancelled],
        [TicketStatus.Resolved] = [],
        [TicketStatus.Cancelled] = [],
    };

    private readonly List<MaintenanceQuote> _quotes = [];

    private MaintenanceTicket()
    {
        Title = string.Empty;
        Description = string.Empty;
    }

    private MaintenanceTicket(
        MaintenanceTicketId id,
        OrganizationId organizationId,
        UnitId unitId,
        UserId? reportedById,
        string title,
        string description,
        MaintenanceCategory category,
        TicketPriority priority)
        : base(id)
    {
        OrganizationId = organizationId;
        UnitId = unitId;
        ReportedById = reportedById;
        Title = title;
        Description = description;
        Category = category;
        Priority = priority;
        Status = TicketStatus.Open;
    }

    public OrganizationId OrganizationId { get; private set; }

    public UnitId UnitId { get; private set; }

    public UserId? ReportedById { get; private set; }

    public string Title { get; private set; }

    public string Description { get; private set; }

    public MaintenanceCategory Category { get; private set; }

    public TicketPriority Priority { get; private set; }

    public TicketStatus Status { get; private set; }

    public IReadOnlyCollection<MaintenanceQuote> Quotes => _quotes.AsReadOnly();

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static bool CanTransitionTo(TicketStatus current, TicketStatus next) =>
        AllowedTransitions.TryGetValue(current, out var allowed) &&
        allowed.Contains(next);

    public static Result<MaintenanceTicket> Create(
        OrganizationId organizationId,
        UnitId unitId,
        UserId? reportedById,
        string? title,
        string? description,
        MaintenanceCategory category = MaintenanceCategory.Other,
        TicketPriority priority = TicketPriority.Normal)
    {
        var identityCheck = Guard.FirstFailureOrSuccess(
            Guard.Against(organizationId == default, MaintenanceTicketErrors.InvalidOrganization),
            Guard.Against(unitId == default, MaintenanceTicketErrors.InvalidUnit),
            Guard.Against(!Enum.IsDefined(category), MaintenanceTicketErrors.InvalidCategory),
            Guard.Against(!Enum.IsDefined(priority), MaintenanceTicketErrors.InvalidPriority));

        if (identityCheck.IsFailure)
        {
            return identityCheck.Error;
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            return MaintenanceTicketErrors.InvalidTitle;
        }

        var normalizedTitle = title.Trim();
        if (normalizedTitle.Length > MaxTitleLength)
        {
            return MaintenanceTicketErrors.InvalidTitle;
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            return MaintenanceTicketErrors.InvalidDescription;
        }

        var normalizedDescription = description.Trim();
        if (normalizedDescription.Length > MaxDescriptionLength)
        {
            return MaintenanceTicketErrors.InvalidDescription;
        }

        var ticket = new MaintenanceTicket(
            MaintenanceTicketId.New(),
            organizationId,
            unitId,
            reportedById,
            normalizedTitle,
            normalizedDescription,
            category,
            priority);

        ticket.Raise(new MaintenanceTicketCreatedDomainEvent(
            ticket.Id,
            ticket.OrganizationId,
            ticket.ReportedById,
            ticket.Priority));

        return ticket;
    }

    public Result<MaintenanceQuote> AddQuote(string? vendor, Money amount, string? notes = null)
    {
        ArgumentNullException.ThrowIfNull(amount);

        if (Status is TicketStatus.Resolved or TicketStatus.Cancelled)
        {
            return MaintenanceTicketErrors.TicketClosed;
        }

        var quoteResult = MaintenanceQuote.Create(Id, vendor, amount, notes);
        if (quoteResult.IsFailure)
        {
            return quoteResult.Error;
        }

        var quote = quoteResult.Value;
        _quotes.Add(quote);
        Status = TicketStatus.WaitingQuote;

        Raise(new MaintenanceQuoteSubmittedDomainEvent(
            Id,
            quote.Id,
            OrganizationId,
            quote.Vendor,
            quote.Amount));

        return quote;
    }

    public Result<MaintenanceQuote> DecideQuote(
        MaintenanceQuoteId quoteId,
        bool approved,
        UserId approverId,
        DateTimeOffset now)
    {
        if (approverId == default)
        {
            return MaintenanceTicketErrors.InvalidApprover;
        }

        var quote = _quotes.FirstOrDefault(q => q.Id == quoteId);
        if (quote is null)
        {
            return MaintenanceTicketErrors.QuoteNotFound;
        }

        if (Status is TicketStatus.Resolved or TicketStatus.Cancelled ||
            quote.Status != QuoteStatus.Pending)
        {
            return MaintenanceTicketErrors.QuoteAlreadyDecided;
        }

        if (approved)
        {
            quote.Approve(approverId, now);
            Status = TicketStatus.Approved;

            Raise(new MaintenanceQuoteApprovedDomainEvent(
                Id,
                quote.Id,
                OrganizationId,
                approverId,
                now));
        }
        else
        {
            quote.Reject();

            Raise(new MaintenanceQuoteRejectedDomainEvent(
                Id,
                quote.Id,
                OrganizationId,
                approverId,
                now));
        }

        return quote;
    }

    public Result ChangeStatus(TicketStatus newStatus)
    {
        if (!Enum.IsDefined(newStatus) ||
            newStatus is TicketStatus.Open or TicketStatus.Approved)
        {
            return MaintenanceTicketErrors.StatusNotAllowed;
        }

        if (!CanTransitionTo(Status, newStatus))
        {
            return MaintenanceTicketErrors.TransitionNotAllowed;
        }

        var previousStatus = Status;
        Status = newStatus;

        Raise(new MaintenanceTicketStatusChangedDomainEvent(
            Id,
            OrganizationId,
            previousStatus,
            newStatus));

        return Result.Success();
    }
}
