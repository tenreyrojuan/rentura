using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Payments.Common;

namespace Rentura.Application.Features.Payments.CancelPayment;

public sealed record CancelPaymentCommand(Guid PaymentId) : ICommand<PaymentResponse>;
