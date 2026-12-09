using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.Common;

namespace Rentura.Application.Features.Properties.ArchiveProperty;

public sealed record ArchivePropertyCommand(Guid PropertyId) : ICommand<PropertyListItemResponse>;
