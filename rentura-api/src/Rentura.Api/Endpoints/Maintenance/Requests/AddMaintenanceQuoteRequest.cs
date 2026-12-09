namespace Rentura.Api.Endpoints.Maintenance.Requests;

public sealed record AddMaintenanceQuoteRequest(
    string? Vendor,
    decimal? Amount,
    string? Notes);
