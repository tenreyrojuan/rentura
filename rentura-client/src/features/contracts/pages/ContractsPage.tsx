import { useMemo, useState } from 'react'
import { FileText } from 'lucide-react'
import { useAppContext } from '../../../app/context/useAppContext'
import { EmptyState } from '../../../shared/components/EmptyState'
import { Badge, type BadgeVariant } from '../../../shared/components/ui/Badge'
import { Card, CardBody } from '../../../shared/components/ui/Card'
import { SearchField } from '../../../shared/components/ui/SearchField'
import { SectionHeader } from '../../../shared/components/ui/SectionHeader'
import { Select } from '../../../shared/components/ui/Select'
import { StatStrip } from '../../../shared/components/ui/StatStrip'
import { WorkspaceSkeleton } from '../../../shared/components/ui/WorkspaceSkeleton'
import { formatCurrency } from '../../../shared/i18n/locale'
import {
  type LeaseAgreement,
  type LeaseStatus,
  useLeaseAgreements,
} from '../hooks/useLeaseAgreements'

type LeaseStatusFilter = 'ALL' | LeaseStatus

const statusLabels: Record<LeaseStatus, string> = {
  DRAFT: 'Borrador',
  ACTIVE: 'Vigente',
  EXPIRED: 'Vencido',
  TERMINATED: 'Finalizado',
}

const pageLoadedAt = Date.now()

const statusBadge: Record<LeaseStatus, BadgeVariant> = {
  ACTIVE: 'green',
  DRAFT: 'amber',
  EXPIRED: 'slate',
  TERMINATED: 'slate',
}

export function ContractsPage() {
  const { user, locale } = useAppContext()
  const { leases, loading, error } = useLeaseAgreements()
  const [statusFilter, setStatusFilter] = useState<LeaseStatusFilter>('ALL')
  const [search, setSearch] = useState('')
  const isOwner = user?.role === 'OWNER'

  const filteredLeases = useMemo(() => {
    const query = search.trim().toLocaleLowerCase(locale)
    return leases.filter((lease) => {
      const matchesStatus = statusFilter === 'ALL' || lease.status === statusFilter
      const searchableText = [
        lease.unit.propertyName,
        lease.unit.number,
        lease.tenant.name,
        lease.tenant.email,
      ]
        .join(' ')
        .toLocaleLowerCase(locale)
      return matchesStatus && (!query || searchableText.includes(query))
    })
  }, [leases, locale, search, statusFilter])

  const activeCount = leases.filter((lease) => lease.status === 'ACTIVE').length
  const endingSoonCount = leases.filter((lease) => {
    if (lease.status !== 'ACTIVE') return false
    const daysRemaining = (new Date(lease.endsAt).getTime() - pageLoadedAt) / 86_400_000
    return daysRemaining >= 0 && daysRemaining <= 60
  }).length

  if (loading) {
    return <WorkspaceSkeleton label="Cargando contratos…" />
  }

  return (
    <section className="mx-auto max-w-[1440px] space-y-6 px-5 py-8 sm:space-y-8 sm:px-8 lg:px-12">
      <SectionHeader
        as="h1"
        description={isOwner ? 'Contratos de tu organización' : 'Tu información de alquiler'}
        title="Contratos"
      />

      {isOwner && (
        <StatStrip
          items={[
            { label: 'Contratos vigentes', value: activeCount },
            { label: 'Vencen en 60 días', value: endingSoonCount },
          ]}
          label="Resumen de contratos"
        />
      )}

      <section
        aria-label="Listado de contratos"
        className="space-y-4"
      >
        <Card>
          <CardBody className="flex flex-col gap-3 sm:flex-row sm:items-end">
            <SearchField
              className="flex-1"
              id="contract-search"
              label="Buscar contratos por propiedad, unidad o inquilino"
              onChange={(event) => setSearch(event.target.value)}
              placeholder="Buscar contratos"
              value={search}
            />
            <div className="sm:w-56">
              <Select<LeaseStatusFilter>
                id="contract-status"
                label="Estado del contrato"
                onChange={setStatusFilter}
                value={statusFilter}
              >
                <option value="ALL">Todos los estados</option>
                {Object.entries(statusLabels).map(([status, label]) => (
                  <option
                    key={status}
                    value={status}
                  >
                    {label}
                  </option>
                ))}
              </Select>
            </div>
          </CardBody>
        </Card>

        {error && (
          <p
            className="border-l-4 border-[var(--accent-rose)] bg-[var(--accent-rose-soft)] px-4 py-3 text-sm text-[var(--accent-rose)]"
            role="alert"
          >
            {error}
          </p>
        )}
        {filteredLeases.length ? (
          <div className="grid gap-4 lg:grid-cols-2">
            {filteredLeases.map((lease) => (
              <LeaseCard
                isOwner={isOwner}
                key={lease.id}
                lease={lease}
                locale={locale}
              />
            ))}
          </div>
        ) : (
          <EmptyState
            description={
              leases.length
                ? 'Prueba con otro filtro o término de búsqueda.'
                : isOwner
                  ? 'Cuando agregues un contrato, aparecerá aquí.'
                  : 'No hay contratos asociados a tu cuenta todavía.'
            }
            title={leases.length ? 'No hay coincidencias' : 'Aún no hay contratos'}
          />
        )}
      </section>
    </section>
  )
}

interface LeaseCardProps {
  lease: LeaseAgreement
  isOwner: boolean
  locale: string
}

function LeaseCard({ lease, isOwner, locale }: LeaseCardProps) {
  return (
    <article className="border border-[var(--border)] bg-[var(--surface)] p-5 transition-colors duration-[var(--duration-base)] ease-[var(--ease-out)] hover:bg-[var(--elevated)]">
      <header className="flex items-start justify-between gap-3">
        <div className="flex items-start gap-3">
          <span className="grid size-10 shrink-0 place-items-center bg-[var(--muted)] text-[var(--brand-green)]">
            <FileText
              aria-hidden="true"
              size={18}
              strokeWidth={1.8}
            />
          </span>
          <div>
            <h3 className=" text-xl  text-[var(--brand-ink)]">{lease.unit.propertyName}</h3>
            <p className="mt-1 text-sm text-[var(--text-secondary)]">
              Unidad {lease.unit.number} · {lease.unit.city}
            </p>
          </div>
        </div>
        <Badge variant={statusBadge[lease.status]}>{statusLabels[lease.status]}</Badge>
      </header>

      {isOwner && (
        <p className="mt-4 border-l-2 border-[var(--border-strong)] bg-[var(--canvas)] px-3 py-2 text-sm text-[var(--text-secondary)]">
          Inquilino: <strong className="text-[var(--brand-ink)]">{lease.tenant.name}</strong>
        </p>
      )}

      <dl className="mt-4 grid grid-cols-2 gap-4 border-t border-[var(--border)] pt-4">
        <Detail
          label="Alquiler mensual"
          value={formatCurrency(lease.monthlyRent, locale)}
        />
        <Detail
          label="Depósito"
          value={formatCurrency(lease.deposit, locale)}
        />
        <Detail
          label="Inicio"
          value={new Intl.DateTimeFormat(locale, { dateStyle: 'medium' }).format(
            new Date(lease.startsAt),
          )}
        />
        <Detail
          label="Vencimiento"
          value={new Intl.DateTimeFormat(locale, { dateStyle: 'medium' }).format(
            new Date(lease.endsAt),
          )}
        />
      </dl>
    </article>
  )
}

interface DetailProps {
  label: string
  value: string
}

function Detail({ label, value }: DetailProps) {
  return (
    <div>
      <dt className="text-xs font-medium text-[var(--text-tertiary)]">{label}</dt>
      <dd className="mt-1 text-sm font-semibold text-[var(--brand-ink)]">{value}</dd>
    </div>
  )
}
