using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.Common;

namespace Rentura.Application.Features.Properties.CreateProperty;

public sealed record CreatePropertyCommand(
    string? Name,
    string? Address,
    string? City) : ICommand<PropertyListItemResponse>;
