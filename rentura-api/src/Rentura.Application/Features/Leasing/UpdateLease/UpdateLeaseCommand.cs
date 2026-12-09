using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Leasing.Common;

namespace Rentura.Application.Features.Leasing.UpdateLease;

public sealed record UpdateLeaseCommand(
    Guid LeaseId,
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
