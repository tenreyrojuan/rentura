using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.Common;

namespace Rentura.Application.Features.Properties.UpdateProperty;

public sealed record UpdatePropertyCommand(
    Guid PropertyId,
    string? Name,
    string? Address,
    string? City,
    string? Status) : ICommand<PropertyListItemResponse>;
