using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Payments.Common;

namespace Rentura.Application.Features.Payments.UpdatePayment;

public sealed record UpdatePaymentCommand(
    Guid PaymentId,
    string? Description,
    decimal? Amount,
    string? DueAt,
    string? Reference) : ICommand<PaymentResponse>;
