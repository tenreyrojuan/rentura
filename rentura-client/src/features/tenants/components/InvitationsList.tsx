import { Send } from 'lucide-react'
import { EmptyState } from '../../../shared/components/EmptyState'
import { Button } from '../../../shared/components/ui/Button'
import { Card, CardBody, CardHeader } from '../../../shared/components/ui/Card'
import type {
  CancelInvitationResponse,
  InviteTenantResponse,
  TenantInvitation,
} from '../infrastructure/tenantService'
import { InvitationRow } from './InvitationRow'

export interface InvitationsListProps {
  invitations: TenantInvitation[]
  onCancel: (id: string) => Promise<CancelInvitationResponse | null>
  onResend: (id: string) => Promise<InviteTenantResponse | null>
  onInvite: () => void
}

export function InvitationsList({
  invitations,
  onCancel,
  onResend,
  onInvite,
}: InvitationsListProps) {
  return (
    <section aria-label="Invitaciones enviadas">
      <Card>
        <CardHeader>
          <div className="flex items-center gap-3">
            <span className="grid size-10 place-items-center bg-(--muted) text-(--brand-green)">
              <Send
                aria-hidden="true"
                size={19}
                strokeWidth={1.8}
              />
            </span>
            <div>
              <h3 className=" text-xl  text-(--brand-ink)">Invitaciones enviadas</h3>
              <p className="mt-0.5 text-sm text-(--text-secondary)">
                Estado de los enlaces de invitación pendientes.
              </p>
            </div>
          </div>
        </CardHeader>
        <CardBody>
          {invitations.length ? (
            <ul className="divide-y divide-(--border)">
              {invitations.map((invitation) => (
                <li key={invitation.id}>
                  <InvitationRow
                    invitation={invitation}
                    onCancel={onCancel}
                    onResend={onResend}
                  />
                </li>
              ))}
            </ul>
          ) : (
            <EmptyState
              description="Aquí verás las invitaciones que envíes. El enlace vence a los 7 días y se usa una sola vez."
              title="No hay invitaciones activas"
            >
              <Button
                onClick={onInvite}
                size="sm"
                type="button"
                variant="secondary"
              >
                Enviar una invitación
              </Button>
            </EmptyState>
          )}
        </CardBody>
      </Card>
    </section>
  )
}
