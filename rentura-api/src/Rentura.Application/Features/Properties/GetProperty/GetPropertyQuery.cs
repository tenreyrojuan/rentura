using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.Common;

namespace Rentura.Application.Features.Properties.GetProperty;

public sealed record GetPropertyQuery(Guid PropertyId) : IQuery<PropertyListItemResponse>;
