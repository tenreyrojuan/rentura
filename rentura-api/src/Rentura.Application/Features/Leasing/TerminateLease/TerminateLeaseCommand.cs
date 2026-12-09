using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Leasing.Common;

namespace Rentura.Application.Features.Leasing.TerminateLease;

public sealed record TerminateLeaseCommand(Guid LeaseId) : ICommand<LeaseResponse>;
