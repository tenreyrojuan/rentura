using Rentura.Domain.Common;
using Rentura.Domain.Organizations;
using Rentura.SharedKernel;

namespace Rentura.Domain.Identity;

public sealed class Membership : Entity<MembershipId>, ICreatedEntity
{
    private Membership()
    {
    }

    private Membership(
        MembershipId id,
        OrganizationId organizationId,
        UserId userId,
        UserRole role,
        MembershipStatus status)
        : base(id)
    {
        OrganizationId = organizationId;
        UserId = userId;
        Role = role;
        Status = status;
    }

    public OrganizationId OrganizationId { get; private set; }

    public UserId UserId { get; private set; }

    public UserRole Role { get; private set; }

    public MembershipStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    internal static Membership Create(
        OrganizationId organizationId,
        UserId userId,
        UserRole role,
        MembershipStatus status) =>
        new(MembershipId.New(), organizationId, userId, role, status);

    internal void Activate()
    {
        Status = MembershipStatus.Active;
    }

    internal void ActivateAsTenant()
    {
        Role = UserRole.Tenant;
        Status = MembershipStatus.Active;
    }

    internal void Suspend()
    {
        Status = MembershipStatus.Suspended;
    }
}
