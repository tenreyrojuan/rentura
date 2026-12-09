using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.Common;

namespace Rentura.Application.Features.Properties.ListProperties;

public sealed record ListPropertiesQuery(
    bool IncludeInactive) : IQuery<IReadOnlyList<PropertyListItemResponse>>;
