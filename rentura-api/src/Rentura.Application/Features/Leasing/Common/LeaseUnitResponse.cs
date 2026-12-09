namespace Rentura.Application.Features.Leasing.Common;

public sealed record LeaseUnitResponse(
    Guid Id,
    string Number,
    string PropertyName,
    string Address,
    string City);
