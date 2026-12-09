using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.SharedKernel;

namespace Rentura.Domain.Maintenance;

public sealed class MaintenanceQuote : Entity<MaintenanceQuoteId>, ICreatedEntity
{
    public const int MaxVendorLength = 120;
    public const int MaxNotesLength = 1000;

    private MaintenanceQuote()
    {
        Vendor = string.Empty;
        Amount = Money.Zero();
    }

    private MaintenanceQuote(
        MaintenanceQuoteId id,
        MaintenanceTicketId ticketId,
        string vendor,
        Money amount,
        string? notes)
        : base(id)
    {
        TicketId = ticketId;
        Vendor = vendor;
        Amount = amount;
        Notes = notes;
        Status = QuoteStatus.Pending;
    }

    public MaintenanceTicketId TicketId { get; private set; }

    public string Vendor { get; private set; }

    public Money Amount { get; private set; }

    public string? Notes { get; private set; }

    public QuoteStatus Status { get; private set; }

    public DateTimeOffset? ApprovedAt { get; private set; }

    public UserId? ApprovedById { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    internal static Result<MaintenanceQuote> Create(
        MaintenanceTicketId ticketId,
        string? vendor,
        Money amount,
        string? notes)
    {
        ArgumentNullException.ThrowIfNull(amount);

        if (string.IsNullOrWhiteSpace(vendor))
        {
            return MaintenanceTicketErrors.InvalidQuoteInput;
        }

        var normalizedVendor = vendor.Trim();
        if (normalizedVendor.Length > MaxVendorLength || amount.Amount <= 0m)
        {
            return MaintenanceTicketErrors.InvalidQuoteInput;
        }

        string? normalizedNotes = null;
        if (!string.IsNullOrWhiteSpace(notes))
        {
            normalizedNotes = notes.Trim();
            if (normalizedNotes.Length > MaxNotesLength)
            {
                return MaintenanceTicketErrors.QuoteNotesTooLong;
            }
        }

        return new MaintenanceQuote(
            MaintenanceQuoteId.New(),
            ticketId,
            normalizedVendor,
            amount with { },
            normalizedNotes);
    }

    internal void Approve(UserId approvedById, DateTimeOffset approvedAt)
    {
        Status = QuoteStatus.Approved;
        ApprovedById = approvedById;
        ApprovedAt = approvedAt;
    }

    internal void Reject()
    {
        Status = QuoteStatus.Rejected;
        ApprovedById = null;
        ApprovedAt = null;
    }
}
