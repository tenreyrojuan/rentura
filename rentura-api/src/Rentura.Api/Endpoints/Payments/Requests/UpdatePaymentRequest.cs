namespace Rentura.Api.Endpoints.Payments.Requests;

public sealed record UpdatePaymentRequest(
    string? Description,
    decimal? Amount,
    string? DueAt,
    string? Reference);
