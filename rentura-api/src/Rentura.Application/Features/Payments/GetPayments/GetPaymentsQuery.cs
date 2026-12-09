using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Payments.Common;
using Rentura.Domain.Payments;

namespace Rentura.Application.Features.Payments.GetPayments;

public sealed record GetPaymentsQuery(
    PaymentStatus? Status = null,
    PaymentCategory? Category = null,
    Guid? LeaseId = null) : IQuery<IReadOnlyList<PaymentResponse>>;
