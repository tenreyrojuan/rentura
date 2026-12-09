using Rentura.Domain.Properties;

namespace Rentura.Application.Features.Properties.Common;

public sealed record PropertyListItemResponse(
    Guid Id,
    string Name,
    string Address,
    string City,
    PropertyStatus Status,
    int Units,
    int Occupied);
