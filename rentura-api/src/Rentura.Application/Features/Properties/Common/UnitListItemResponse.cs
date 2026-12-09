using Rentura.Domain.Properties;

namespace Rentura.Application.Features.Properties.Common;

public sealed record UnitListItemResponse(
    Guid Id,
    string Number,
    decimal MonthlyRent,
    UnitStatus Status);
