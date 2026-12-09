using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Payments.Common;

namespace Rentura.Application.Features.Payments.MarkPaymentPaid;

public sealed record MarkPaymentPaidCommand(
    Guid PaymentId,
    string? Reference) : ICommand<PaymentResponse>;
