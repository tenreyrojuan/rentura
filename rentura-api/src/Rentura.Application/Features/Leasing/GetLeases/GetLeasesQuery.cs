using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Leasing.Common;

namespace Rentura.Application.Features.Leasing.GetLeases;

public sealed record GetLeasesQuery : IQuery<IReadOnlyList<LeaseResponse>>;
