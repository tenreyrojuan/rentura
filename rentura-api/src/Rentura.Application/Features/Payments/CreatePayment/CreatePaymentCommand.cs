using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Payments.Common;

namespace Rentura.Application.Features.Payments.CreatePayment;

public sealed record CreatePaymentCommand(
    string? LeaseId,
    string? Category,
    string? Provider,
    string? PeriodLabel,
    string? Description,
    decimal? Amount,
    string? DueAt,
    string? Reference) : ICommand<PaymentResponse>;
