namespace Rentura.Api.Endpoints.Leasing.Requests;

public sealed record CreateLeaseRequest(
    string? UnitId,
    string? TenantId,
    string? StartsAt,
    string? EndsAt,
    decimal? MonthlyRent,
    decimal? Deposit,
    string? Currency,
    int? DueDay,
    string? AdjustmentIndex,
    int? AdjustmentFrequencyMonths,
    string? RoundingRule,
    string? Status);
