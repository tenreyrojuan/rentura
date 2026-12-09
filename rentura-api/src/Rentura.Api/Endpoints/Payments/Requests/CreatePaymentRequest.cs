namespace Rentura.Api.Endpoints.Payments.Requests;

public sealed record CreatePaymentRequest(
    string? LeaseId,
    string? Category,
    string? Provider,
    string? PeriodLabel,
    string? Description,
    decimal? Amount,
    string? DueAt,
    string? Reference);
