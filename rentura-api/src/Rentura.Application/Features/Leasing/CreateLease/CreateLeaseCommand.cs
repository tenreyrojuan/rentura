using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Leasing.Common;

namespace Rentura.Application.Features.Leasing.CreateLease;

public sealed record CreateLeaseCommand(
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
    string? Status) : ICommand<LeaseResponse>;
