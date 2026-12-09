using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.SharedKernel;

namespace Rentura.Domain.Payments.Events;

public sealed record PaymentMarkedAsPaidDomainEvent(
    RentalPaymentId PaymentId,
    OrganizationId OrganizationId,
    LeaseId LeaseId,
    UserId? RecordedById,
    DateTimeOffset PaidAt) : IDomainEvent;
