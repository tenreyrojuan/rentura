import type { Tenant, TenantInvitation } from '../infrastructure/tenantService'

export interface TenantStatItem {
  readonly label: string
  readonly value: number
}

export function buildTenantStats(
  tenants: readonly Tenant[],
  invitations: readonly TenantInvitation[],
): TenantStatItem[] {
  const activeTenantsCount = tenants.filter((tenant) => tenant.status === 'ACTIVE').length
  const pendingInvitationsCount = invitations.filter(
    (invitation) => invitation.status === 'PENDING',
  ).length

  return [
    { label: 'Total de inquilinos', value: tenants.length },
    { label: 'Inquilinos activos', value: activeTenantsCount },
    { label: 'Invitaciones pendientes', value: pendingInvitationsCount },
  ]
}
