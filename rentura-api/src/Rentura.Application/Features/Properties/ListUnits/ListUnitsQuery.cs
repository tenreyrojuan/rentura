using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.Common;

namespace Rentura.Application.Features.Properties.ListUnits;

public sealed record ListUnitsQuery(
    Guid PropertyId,
    bool IncludeInactive) : IQuery<IReadOnlyList<UnitListItemResponse>>;
