namespace Rentura.Api.Endpoints.Properties.Requests;

public sealed record CreateUnitRequest(
    string? Number,
    decimal? MonthlyRent);
