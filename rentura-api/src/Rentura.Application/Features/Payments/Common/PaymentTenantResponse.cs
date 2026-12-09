namespace Rentura.Application.Features.Payments.Common;

public sealed record PaymentTenantResponse(
    Guid Id,
    string Name,
    string Email);
