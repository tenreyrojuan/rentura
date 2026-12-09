using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.Common;

namespace Rentura.Application.Features.Properties.CreateUnit;

public sealed record CreateUnitCommand(
    Guid PropertyId,
    string? Number,
    decimal? MonthlyRent) : ICommand<UnitListItemResponse>;
