using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.Common;

namespace Rentura.Application.Features.Properties.UpdateUnit;

public sealed record UpdateUnitCommand(
    Guid UnitId,
    string? Number,
    decimal? MonthlyRent,
    string? Status) : ICommand<UnitListItemResponse>;
