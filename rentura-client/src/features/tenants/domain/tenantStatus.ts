import type {
  TenantEditableStatus,
  TenantInvitationState,
  TenantStatus,
} from '../infrastructure/tenantService'

export type TenantStatusTone = 'green' | 'amber' | 'rose' | 'slate'

export interface StatusMeta {
  readonly label: string
  readonly variant: TenantStatusTone
}

export const tenantStatusMeta: Record<TenantStatus, StatusMeta> = {
  ACTIVE: { label: 'Activo', variant: 'green' },
  INVITED: { label: 'Invitado', variant: 'amber' },
  SUSPENDED: { label: 'Suspendido', variant: 'rose' },
}

export const invitationStatusMeta: Record<TenantInvitationState, StatusMeta> = {
  PENDING: { label: 'Pendiente', variant: 'amber' },
  ACCEPTED: { label: 'Aceptada', variant: 'green' },
  REVOKED: { label: 'Revocada', variant: 'slate' },
  EXPIRED: { label: 'Expirada', variant: 'rose' },
}

export function getTenantStatusMeta(status: TenantStatus): StatusMeta {
  const meta: StatusMeta | undefined = tenantStatusMeta[status]
  return meta ?? { label: status ?? 'Desconocido', variant: 'slate' }
}

export function getInvitationStatusMeta(status: TenantInvitationState): StatusMeta {
  const meta: StatusMeta | undefined = invitationStatusMeta[status]
  return meta ?? { label: status ?? 'Desconocido', variant: 'slate' }
}

export function getEditableTenantStatus(status: TenantStatus): TenantEditableStatus {
  return status === 'SUSPENDED' ? 'SUSPENDED' : 'ACTIVE'
}

export function canManageInvitation(status: TenantInvitationState): boolean {
  return status === 'PENDING'
}
