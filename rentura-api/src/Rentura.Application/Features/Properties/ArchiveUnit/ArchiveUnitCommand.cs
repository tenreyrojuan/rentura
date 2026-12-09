using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Properties.Common;

namespace Rentura.Application.Features.Properties.ArchiveUnit;

public sealed record ArchiveUnitCommand(Guid UnitId) : ICommand<UnitListItemResponse>;
