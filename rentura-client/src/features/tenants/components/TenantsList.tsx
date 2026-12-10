import { Users } from 'lucide-react'
import { EmptyState } from '../../../shared/components/EmptyState'
import { Button } from '../../../shared/components/ui/Button'
import { Card, CardBody, CardHeader } from '../../../shared/components/ui/Card'
import type { Tenant, UpdateTenantInput } from '../infrastructure/tenantService'
import { TenantRow } from './TenantRow'

export interface TenantsListProps {
  tenants: Tenant[]
  onUpdate: (id: string, input: UpdateTenantInput) => Promise<Tenant | null>
  onInvite: () => void
}

export function TenantsList({ tenants, onUpdate, onInvite }: TenantsListProps) {
  return (
    <section aria-label="Inquilinos registrados">
      <Card>
        <CardHeader>
          <div className="flex items-center gap-3">
            <span className="grid size-10 place-items-center bg-(--muted) text-(--brand-green)">
              <Users
                aria-hidden="true"
                size={19}
                strokeWidth={1.8}
              />
            </span>
            <div>
              <h3 className=" text-xl  text-(--brand-ink)">Inquilinos registrados</h3>
              <p className="mt-0.5 text-sm text-(--text-secondary)">
                Personas que ya aceptaron una invitación.
              </p>
            </div>
          </div>
        </CardHeader>
        <CardBody>
          {tenants.length ? (
            <ul className="divide-y divide-(--border)">
              {tenants.map((tenant) => (
                <li key={tenant.id}>
                  <TenantRow
                    tenant={tenant}
                    onUpdate={onUpdate}
                  />
                </li>
              ))}
            </ul>
          ) : (
            <EmptyState
              description="Invita a tus inquilinos para que puedan acceder a su espacio."
              title="Aún no hay inquilinos"
            >
              <Button
                onClick={onInvite}
                size="sm"
                type="button"
              >
                Invitar inquilino
              </Button>
            </EmptyState>
          )}
        </CardBody>
      </Card>
    </section>
  )
}
