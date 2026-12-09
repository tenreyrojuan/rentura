using Rentura.Domain.Payments;

namespace Rentura.Application.Features.Payments.Common;

public sealed record PaymentResponse(
    Guid Id,
    PaymentCategory Category,
    string Provider,
    string PeriodLabel,
    string? Description,
    decimal Amount,
    string Currency,
    DateTimeOffset DueAt,
    DateTimeOffset? PaidAt,
    string? Reference,
    PaymentStatus Status,
    bool IsOverdue,
    Guid LeaseId,
    string PropertyName,
    string UnitNumber,
    PaymentTenantResponse Tenant,
    DateTimeOffset CreatedAt);
