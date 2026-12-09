using Rentura.Domain.Leasing;

namespace Rentura.Application.Features.Leasing.Common;

public sealed record LeaseResponse(
    Guid Id,
    LeaseStatus Status,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    decimal MonthlyRent,
    decimal Deposit,
    string Currency,
    int DueDay,
    AdjustmentIndex AdjustmentIndex,
    int? AdjustmentFrequencyMonths,
    RoundingRule RoundingRule,
    LeaseUnitResponse Unit,
    LeaseTenantResponse Tenant);
