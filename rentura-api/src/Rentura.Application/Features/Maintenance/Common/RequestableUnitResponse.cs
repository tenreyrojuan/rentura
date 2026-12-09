namespace Rentura.Application.Features.Maintenance.Common;

public sealed record RequestableUnitResponse(
    Guid Id,
    string Number,
    string PropertyName);
