using Rentura.Domain.Identity;
using Rentura.Domain.Leasing;
using Rentura.Domain.Organizations;
using Rentura.SharedKernel;

namespace Rentura.Domain.Payments.Events;

public sealed record RentChargeCreatedDomainEvent(
    RentalPaymentId PaymentId,
    OrganizationId OrganizationId,
    LeaseId LeaseId,
    UserId CreatedById) : IDomainEvent;
