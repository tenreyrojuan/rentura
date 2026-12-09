using Rentura.Domain.Identity;

namespace Rentura.Application.Features.Tenants.Common;

public sealed record TenantResponse(
    Guid Id,
    string Name,
    string Email,
    MembershipStatus Status,
    int ActiveLeaseCount,
    DateTimeOffset JoinedAt);
