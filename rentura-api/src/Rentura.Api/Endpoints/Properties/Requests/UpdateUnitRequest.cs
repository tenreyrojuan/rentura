namespace Rentura.Api.Endpoints.Properties.Requests;

public sealed record UpdateUnitRequest(
    string? Number,
    decimal? MonthlyRent,
    string? Status);
