namespace Rentura.Domain.Tenants;

public enum TenantInvitationState
{
    Pending = 1,
    Accepted = 2,
    Revoked = 3,
    Expired = 4,
}
