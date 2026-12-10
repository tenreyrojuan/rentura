import { useMemo, useState } from 'react'
import { useAppContext } from '../../../app/context/useAppContext'
import { EmptyState } from '../../../shared/components/EmptyState'
import { Notice } from '../../../shared/components/ui/Notice'
import { SectionHeader } from '../../../shared/components/ui/SectionHeader'
import { Select } from '../../../shared/components/ui/Select'
import { StatStrip } from '../../../shared/components/ui/StatStrip'
import { WorkspaceSkeleton } from '../../../shared/components/ui/WorkspaceSkeleton'
import { formatCurrency } from '../../../shared/i18n/locale'
import { useLeaseAgreements } from '../../contracts/hooks/useLeaseAgreements'
import { PaymentCard } from '../components/PaymentCard'
import { PaymentCreateForm } from '../components/PaymentCreateForm'
import { paymentFilterOptions } from '../domain/paymentMetadata'
import { buildPaymentStats, filterPayments } from '../domain/paymentQueries'
import { usePayments } from '../hooks/usePayments'
import type { PaymentFilter } from '../types'

export function PaymentsPage() {
  const { user, locale } = useAppContext()
  const isOwner = user?.role === 'OWNER'
  const { leases, loading: leasesLoading } = useLeaseAgreements()
  const {
    payments,
    loading: paymentsLoading,
    error,
    createPayment,
    updatePayment,
    markPaid,
    cancelPayment,
  } = usePayments()
  const [filter, setFilter] = useState<PaymentFilter>('ALL')

  const activeLeases = useMemo(() => leases.filter((lease) => lease.status === 'ACTIVE'), [leases])
  const filteredPayments = useMemo(() => filterPayments(payments, filter), [filter, payments])
  const stats = useMemo(() => buildPaymentStats(payments), [payments])

  if (leasesLoading || paymentsLoading) {
    return <WorkspaceSkeleton label="Cargando pagos…" />
  }

  return (
    <section className="mx-auto max-w-360 space-y-6 px-5 py-8 sm:space-y-8 sm:px-8 lg:px-12">
      <SectionHeader
        as="h1"
        description="Registro manual de cargos y pagos recibidos. Rentura no procesa dinero."
        title="Pagos"
      />

      {error && <Notice kind="error">{error}</Notice>}

      <StatStrip
        items={[
          { label: 'Cargos pendientes', value: stats.pendingCount },
          { label: 'Pagos registrados', value: formatCurrency(stats.paidTotal, locale) },
        ]}
        label="Resumen de pagos"
      />

      {isOwner && (
        <PaymentCreateForm
          activeLeases={activeLeases}
          locale={locale}
          onCreate={createPayment}
        />
      )}

      <section
        aria-label="Listado de pagos"
        className="space-y-4"
      >
        <header className="flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
          <div>
            <h3 className="text-sm font-bold   text-(--text-tertiary)">
              {isOwner ? 'Cargos y pagos' : 'Mis cargos'}
            </h3>
            <p className="mt-1 text-sm text-(--text-secondary)">
              {filteredPayments.length}{' '}
              {filteredPayments.length === 1 ? 'cargo visible' : 'cargos visibles'}
            </p>
          </div>
          <div className="w-full sm:w-56">
            <Select<PaymentFilter>
              id="payments-filter"
              label="Filtrar por estado"
              onChange={setFilter}
              value={filter}
            >
              {paymentFilterOptions.map((option) => (
                <option
                  key={option.value}
                  value={option.value}
                >
                  {option.label}
                </option>
              ))}
            </Select>
          </div>
        </header>

        {filteredPayments.length ? (
          <div className="space-y-3">
            {filteredPayments.map((payment) => (
              <PaymentCard
                isOwner={isOwner}
                key={payment.id}
                locale={locale}
                onCancel={cancelPayment}
                onMarkPaid={markPaid}
                onUpdate={updatePayment}
                payment={payment}
              />
            ))}
          </div>
        ) : (
          <EmptyState
            description={
              isOwner
                ? 'Crea el primer cargo de un contrato vigente para empezar el seguimiento.'
                : 'Cuando el propietario registre un cargo, aparecerá aquí.'
            }
            title="No hay pagos para mostrar"
          >
            {isOwner && activeLeases.length > 0 && (
              <a
                className="inline-flex min-h-11 items-center text-xs font-semibold   text-(--brand-forest) underline decoration-(--border-strong) underline-offset-4"
                href="#registrar-cargo"
              >
                Ir a registrar un cargo
              </a>
            )}
          </EmptyState>
        )}
      </section>
    </section>
  )
}
