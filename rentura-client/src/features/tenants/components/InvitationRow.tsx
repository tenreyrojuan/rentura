import { useState } from 'react'
import { Send, Trash2 } from 'lucide-react'
import { Badge } from '../../../shared/components/ui/Badge'
import { Button } from '../../../shared/components/ui/Button'
import { formatInvitationDates } from '../domain/tenantFormatters'
import { canManageInvitation, getInvitationStatusMeta } from '../domain/tenantStatus'
import type {
  CancelInvitationResponse,
  InviteTenantResponse,
  TenantInvitation,
} from '../infrastructure/tenantService'

export interface InvitationRowProps {
  invitation: TenantInvitation
  onCancel: (id: string) => Promise<CancelInvitationResponse | null>
  onResend: (id: string) => Promise<InviteTenantResponse | null>
}

export function InvitationRow({ invitation, onCancel, onResend }: InvitationRowProps) {
  const [confirmCancel, setConfirmCancel] = useState(false)
  const statusMeta = getInvitationStatusMeta(invitation.status)
  const canManage = canManageInvitation(invitation.status)
  const { sentLabel, expiresLabel } = formatInvitationDates(
    invitation.createdAt,
    invitation.expiresAt,
  )

  return (
    <div className="flex flex-col gap-3 py-4 sm:flex-row sm:items-center">
      <div className="min-w-0 flex-1">
        <div className="flex flex-wrap items-center gap-2">
          <h4 className=" text-lg  text-(--brand-ink)">{invitation.name}</h4>
          <Badge variant={statusMeta.variant}>{statusMeta.label}</Badge>
        </div>
        <p className="mt-0.5 text-sm text-(--text-secondary)">{invitation.email}</p>
      </div>
      <div className="text-sm text-(--text-tertiary)">
        <span className="block">{sentLabel}</span>
        {expiresLabel && <span className="block">{expiresLabel}</span>}
      </div>
      {canManage && (
        <div className="flex flex-wrap items-center gap-2">
          <Button
            onClick={() => onResend(invitation.id)}
            size="sm"
            variant="secondary"
          >
            <Send
              aria-hidden="true"
              size={14}
            />
            Reenviar
          </Button>
          {confirmCancel ? (
            <span className="inline-flex flex-wrap items-center gap-2 text-xs">
              <span className="text-(--text-secondary)">¿Revocar?</span>
              <Button
                onClick={async () => {
                  await onCancel(invitation.id)
                  setConfirmCancel(false)
                }}
                size="sm"
                variant="danger"
              >
                Sí, revocar
              </Button>
              <Button
                onClick={() => setConfirmCancel(false)}
                size="sm"
                variant="ghost"
              >
                Volver
              </Button>
            </span>
          ) : (
            <Button
              onClick={() => setConfirmCancel(true)}
              size="sm"
              variant="ghost"
            >
              <Trash2
                aria-hidden="true"
                size={14}
              />
              Revocar
            </Button>
          )}
        </div>
      )}
    </div>
  )
}
