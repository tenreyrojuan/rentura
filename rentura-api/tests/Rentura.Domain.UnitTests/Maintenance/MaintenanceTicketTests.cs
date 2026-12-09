using Rentura.Domain.Common;
using Rentura.Domain.Identity;
using Rentura.Domain.Maintenance;
using Rentura.Domain.Maintenance.Events;
using Rentura.Domain.Organizations;
using Rentura.Domain.Properties;

namespace Rentura.Domain.UnitTests.Maintenance;

public sealed class MaintenanceTicketTests
{
    public static TheoryData<TicketStatus, TicketStatus, bool> AllTransitionCases()
    {
        var allowed = new HashSet<(TicketStatus Current, TicketStatus Next)>
        {
            (TicketStatus.Open, TicketStatus.InProgress),
            (TicketStatus.Open, TicketStatus.WaitingQuote),
            (TicketStatus.Open, TicketStatus.Cancelled),
            (TicketStatus.InProgress, TicketStatus.WaitingQuote),
            (TicketStatus.InProgress, TicketStatus.Resolved),
            (TicketStatus.InProgress, TicketStatus.Cancelled),
            (TicketStatus.WaitingQuote, TicketStatus.InProgress),
            (TicketStatus.WaitingQuote, TicketStatus.Cancelled),
            (TicketStatus.Approved, TicketStatus.InProgress),
            (TicketStatus.Approved, TicketStatus.Cancelled),
        };

        var data = new TheoryData<TicketStatus, TicketStatus, bool>();
        foreach (var current in Enum.GetValues<TicketStatus>())
        {
            foreach (var next in Enum.GetValues<TicketStatus>())
            {
                data.Add(current, next, allowed.Contains((current, next)));
            }
        }

        return data;
    }

    [Fact]
    public void Create_WithValidInputs_ShouldTrimFieldsAndRaiseCreatedEvent()
    {
        var orgId = OrganizationId.New();
        var unitId = UnitId.New();
        var reporterId = UserId.New();

        var result = MaintenanceTicket.Create(
            orgId,
            unitId,
            reporterId,
            "  Pérdida de agua  ",
            "  Gotea debajo de la pileta de cocina.  ",
            MaintenanceCategory.Plumbing,
            TicketPriority.Emergency);

        Assert.True(result.IsSuccess);
        var ticket = result.Value;
        Assert.Equal(orgId, ticket.OrganizationId);
        Assert.Equal(unitId, ticket.UnitId);
        Assert.Equal(reporterId, ticket.ReportedById);
        Assert.Equal("Pérdida de agua", ticket.Title);
        Assert.Equal("Gotea debajo de la pileta de cocina.", ticket.Description);
        Assert.Equal(MaintenanceCategory.Plumbing, ticket.Category);
        Assert.Equal(TicketPriority.Emergency, ticket.Priority);
        Assert.Equal(TicketStatus.Open, ticket.Status);
        Assert.Empty(ticket.Quotes);

        var createdEvent = Assert.Single(ticket.DomainEvents);
        var typedEvent = Assert.IsType<MaintenanceTicketCreatedDomainEvent>(createdEvent);
        Assert.Equal(ticket.Id, typedEvent.TicketId);
        Assert.Equal(orgId, typedEvent.OrganizationId);
        Assert.Equal(reporterId, typedEvent.ReportedById);
        Assert.Equal(TicketPriority.Emergency, typedEvent.Priority);
    }

    [Fact]
    public void Create_WithInvalidFields_ShouldReturnExpectedDomainErrors()
    {
        var orgId = OrganizationId.New();
        var unitId = UnitId.New();

        Assert.Equal(
            MaintenanceTicketErrors.InvalidOrganization,
            MaintenanceTicket.Create(default, unitId, null, "Título", "Descripción").Error);

        Assert.Equal(
            MaintenanceTicketErrors.InvalidUnit,
            MaintenanceTicket.Create(orgId, default, null, "Título", "Descripción").Error);

        Assert.Equal(
            MaintenanceTicketErrors.InvalidCategory,
            MaintenanceTicket.Create(orgId, unitId, null, "Título", "Descripción", (MaintenanceCategory)999).Error);

        Assert.Equal(
            MaintenanceTicketErrors.InvalidPriority,
            MaintenanceTicket.Create(
                orgId,
                unitId,
                null,
                "Título",
                "Descripción",
                MaintenanceCategory.Other,
                (TicketPriority)999).Error);

        Assert.Equal(
            MaintenanceTicketErrors.InvalidTitle,
            MaintenanceTicket.Create(orgId, unitId, null, "   ", "Descripción").Error);

        Assert.Equal(
            MaintenanceTicketErrors.InvalidTitle,
            MaintenanceTicket.Create(orgId, unitId, null, new string('a', 121), "Descripción").Error);

        Assert.Equal(
            MaintenanceTicketErrors.InvalidDescription,
            MaintenanceTicket.Create(orgId, unitId, null, "Título", "   ").Error);

        Assert.Equal(
            MaintenanceTicketErrors.InvalidDescription,
            MaintenanceTicket.Create(orgId, unitId, null, "Título", new string('a', 2001)).Error);
    }

    [Fact]
    public void AddQuote_WithInvalidInputs_ShouldReturnValidationErrors()
    {
        var ticket = MaintenanceTicket.Create(
            OrganizationId.New(),
            UnitId.New(),
            UserId.New(),
            "Calefón",
            "No enciende.").Value;

        Assert.Equal(
            MaintenanceTicketErrors.InvalidQuoteInput,
            ticket.AddQuote("   ", Money.Create(10_000m).Value).Error);

        Assert.Equal(
            MaintenanceTicketErrors.InvalidQuoteInput,
            ticket.AddQuote(new string('v', 121), Money.Create(10_000m).Value).Error);

        Assert.Equal(
            MaintenanceTicketErrors.InvalidQuoteInput,
            ticket.AddQuote("Proveedor", Money.Zero()).Error);

        Assert.Equal(
            MaintenanceTicketErrors.QuoteNotesTooLong,
            ticket.AddQuote("Proveedor", Money.Create(10_000m).Value, new string('n', 1001)).Error);

        var whitespaceNotesResult = ticket.AddQuote("  Proveedor ", Money.Create(15_000m).Value, "   ");
        Assert.True(whitespaceNotesResult.IsSuccess);
        Assert.Equal("Proveedor", whitespaceNotesResult.Value.Vendor);
        Assert.Null(whitespaceNotesResult.Value.Notes);
    }

    [Fact]
    public void MaintenanceTicket_QuoteAndTransitionWorkflow_ShouldEnforceStateMachine()
    {
        var orgId = OrganizationId.New();
        var reporterId = UserId.New();
        var ownerId = UserId.New();
        var now = new DateTimeOffset(2026, 11, 22, 12, 0, 0, TimeSpan.Zero);

        var ticket = MaintenanceTicket.Create(
            orgId,
            UnitId.New(),
            reporterId,
            "Revisar calefón",
            "El agua caliente demora en salir.",
            MaintenanceCategory.Gas,
            TicketPriority.Normal).Value;

        Assert.Equal(TicketStatus.Open, ticket.Status);
        Assert.Contains(ticket.DomainEvents, evt => evt is MaintenanceTicketCreatedDomainEvent);

        Assert.Equal(
            MaintenanceTicketErrors.StatusNotAllowed,
            ticket.ChangeStatus(TicketStatus.Open).Error);
        Assert.Equal(
            MaintenanceTicketErrors.StatusNotAllowed,
            ticket.ChangeStatus(TicketStatus.Approved).Error);
        Assert.Equal(
            MaintenanceTicketErrors.StatusNotAllowed,
            ticket.ChangeStatus((TicketStatus)999).Error);
        Assert.Equal(
            MaintenanceTicketErrors.TransitionNotAllowed,
            ticket.ChangeStatus(TicketStatus.Resolved).Error);

        var quoteOne = ticket.AddQuote("Gasista Pérez", Money.Create(45_000m).Value, "Cambio diafragma").Value;
        Assert.Equal(TicketStatus.WaitingQuote, ticket.Status);
        Assert.Contains(ticket.DomainEvents, evt => evt is MaintenanceQuoteSubmittedDomainEvent);

        var quoteTwo = ticket.AddQuote("Gasista López", Money.Create(40_000m).Value).Value;

        Assert.Equal(
            MaintenanceTicketErrors.InvalidApprover,
            ticket.DecideQuote(quoteOne.Id, approved: true, default, now).Error);
        Assert.Equal(
            MaintenanceTicketErrors.QuoteNotFound,
            ticket.DecideQuote(MaintenanceQuoteId.New(), approved: true, ownerId, now).Error);

        var rejectResult = ticket.DecideQuote(quoteOne.Id, approved: false, ownerId, now);
        Assert.True(rejectResult.IsSuccess);
        Assert.Equal(QuoteStatus.Rejected, quoteOne.Status);
        Assert.Null(quoteOne.ApprovedAt);
        Assert.Null(quoteOne.ApprovedById);
        Assert.Equal(TicketStatus.WaitingQuote, ticket.Status);
        Assert.Contains(ticket.DomainEvents, evt => evt is MaintenanceQuoteRejectedDomainEvent);

        var approveResult = ticket.DecideQuote(quoteTwo.Id, approved: true, ownerId, now.AddMinutes(5));
        Assert.True(approveResult.IsSuccess);
        Assert.Equal(QuoteStatus.Approved, quoteTwo.Status);
        Assert.Equal(ownerId, quoteTwo.ApprovedById);
        Assert.Equal(now.AddMinutes(5), quoteTwo.ApprovedAt);
        Assert.Equal(TicketStatus.Approved, ticket.Status);
        Assert.Contains(ticket.DomainEvents, evt => evt is MaintenanceQuoteApprovedDomainEvent);

        Assert.Equal(
            MaintenanceTicketErrors.QuoteAlreadyDecided,
            ticket.DecideQuote(quoteTwo.Id, approved: false, ownerId, now).Error);

        Assert.True(ticket.ChangeStatus(TicketStatus.InProgress).IsSuccess);
        Assert.True(ticket.ChangeStatus(TicketStatus.Resolved).IsSuccess);

        var statusChangedEvents = ticket.DomainEvents
            .OfType<MaintenanceTicketStatusChangedDomainEvent>()
            .ToList();
        Assert.Equal(2, statusChangedEvents.Count);
        Assert.Equal(TicketStatus.Approved, statusChangedEvents[0].PreviousStatus);
        Assert.Equal(TicketStatus.InProgress, statusChangedEvents[0].NewStatus);
        Assert.Equal(TicketStatus.InProgress, statusChangedEvents[1].PreviousStatus);
        Assert.Equal(TicketStatus.Resolved, statusChangedEvents[1].NewStatus);

        Assert.Equal(
            MaintenanceTicketErrors.TicketClosed,
            ticket.AddQuote("Otro", Money.Create(10_000m).Value).Error);
        Assert.Equal(
            MaintenanceTicketErrors.TransitionNotAllowed,
            ticket.ChangeStatus(TicketStatus.Cancelled).Error);
    }

    [Fact]
    public void DecideQuote_WhenTicketIsClosed_ShouldReturnQuoteAlreadyDecided()
    {
        var ticket = MaintenanceTicket.Create(
            OrganizationId.New(),
            UnitId.New(),
            UserId.New(),
            "Pintura",
            "Retocar humedad.").Value;

        var quote = ticket.AddQuote("Pintor", Money.Create(25_000m).Value).Value;
        Assert.True(ticket.ChangeStatus(TicketStatus.Cancelled).IsSuccess);

        var decisionResult = ticket.DecideQuote(
            quote.Id,
            approved: true,
            UserId.New(),
            new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero));

        Assert.True(decisionResult.IsFailure);
        Assert.Equal(MaintenanceTicketErrors.QuoteAlreadyDecided, decisionResult.Error);
    }

    [Theory]
    [MemberData(nameof(AllTransitionCases))]
    public void CanTransitionTo_ShouldMatchTransitionTable(
        TicketStatus current,
        TicketStatus next,
        bool expected)
    {
        Assert.Equal(expected, MaintenanceTicket.CanTransitionTo(current, next));
    }
}
