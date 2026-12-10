import { useMemo, useState } from 'react'
import { CircleDollarSign, ReceiptText } from 'lucide-react'
import { useForm, useWatch } from 'react-hook-form'
import { useAppContext } from '../../../app/context/useAppContext'
import { EmptyState } from '../../../shared/components/EmptyState'
import { Badge, type BadgeVariant } from '../../../shared/components/ui/Badge'
import { Button } from '../../../shared/components/ui/Button'
import { Card, CardBody, CardHeader } from '../../../shared/components/ui/Card'
import { Input } from '../../../shared/components/ui/Input'
import { Notice } from '../../../shared/components/ui/Notice'
import { SectionHeader } from '../../../shared/components/ui/SectionHeader'
import { StatStrip } from '../../../shared/components/ui/StatStrip'
import { FormSelect, Select } from '../../../shared/components/ui/Select'
import { WorkspaceSkeleton } from '../../../shared/components/ui/WorkspaceSkeleton'
import { formatCurrency } from '../../../shared/i18n/locale'
import { type LeaseAgreement, useLeaseAgreements } from '../../contracts/hooks/useLeaseAgreements'
import { usePayments } from '../hooks/usePayments'
import type {
  CreatePaymentInput,
  PaymentCategory,
  PaymentFilter,
  PaymentView,
  UpdatePaymentInput,
  UtilityProvider,
} from '../types'

const categoryLabels: Record<PaymentCategory, string> = {
  RENT: 'Alquiler',
  DEPOSIT: 'Depósito',
  UTILITY: 'Servicio',
  MAINTENANCE: 'Mantenimiento',
  OTHER: 'Otro cargo',
}

const providerLabels: Record<UtilityProvider, string> = {
  EDET: 'EDET',
  SAT: 'SAT',
  NATURGY_NOA: 'Naturgy NOA',
  OTHER: 'Otro servicio',
}

const currentPeriod = (() => {
  const now = new Date()
  return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}`
})()

interface PeriodOption {
  value: string
  label: string
}

function periodOptions(locale: string): PeriodOption[] {
  const now = new Date()
  return Array.from({ length: 14 }, (_, index) => {
    const date = new Date(now.getFullYear(), now.getMonth() - 11 + index, 1)
    const value = `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}`
    const label = new Intl.DateTimeFormat(locale, { month: 'long', year: 'numeric' }).format(date)
    return { value, label }
  })
}

function getPaymentStatusMeta(payment: PaymentView): { label: string; variant: BadgeVariant } {
  if (payment.status === 'PAID') return { label: 'Recibido', variant: 'green' }
  if (payment.status === 'CANCELLED') return { label: 'Cancelado', variant: 'slate' }
  if (payment.isOverdue) return { label: 'Vencido', variant: 'rose' }
  return { label: 'Pendiente', variant: 'amber' }
}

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
  const activeLeases = leases.filter((lease) => lease.status === 'ACTIVE')

  const filteredPayments = useMemo(() => {
    if (filter === 'ALL') return payments
    if (filter === 'OVERDUE') return payments.filter((payment) => payment.isOverdue)
    return payments.filter((payment) => payment.status === filter)
  }, [filter, payments])

  const pendingCount = payments.filter((payment) => payment.status === 'PENDING').length
  const paidTotal = payments
    .filter((payment) => payment.status === 'PAID')
    .reduce((sum, payment) => sum + payment.amount, 0)

  if (leasesLoading || paymentsLoading) {
    return <WorkspaceSkeleton label="Cargando pagos…" />
  }

  return (
    <section className="mx-auto max-w-[1440px] space-y-6 px-5 py-8 sm:space-y-8 sm:px-8 lg:px-12">
      <SectionHeader
        as="h1"
        description="Registro manual de cargos y pagos recibidos. Rentura no procesa dinero."
        title="Pagos"
      />

      {error && <Notice kind="error">{error}</Notice>}

      <StatStrip
        items={[
          { label: 'Cargos pendientes', value: pendingCount },
          { label: 'Pagos registrados', value: formatCurrency(paidTotal, locale) },
        ]}
        label="Resumen de pagos"
      />

      {isOwner && (
        <CreatePaymentForm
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
            <h3 className="text-sm font-bold   text-[var(--text-tertiary)]">
              {isOwner ? 'Cargos y pagos' : 'Mis cargos'}
            </h3>
            <p className="mt-1 text-sm text-[var(--text-secondary)]">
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
              <option value="ALL">Todos</option>
              <option value="PENDING">Pendientes</option>
              <option value="OVERDUE">Vencidos</option>
              <option value="PAID">Recibidos</option>
              <option value="CANCELLED">Cancelados</option>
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
                className="inline-flex min-h-11 items-center text-xs font-semibold   text-[var(--brand-forest)] underline decoration-[var(--border-strong)] underline-offset-4"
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

interface CreatePaymentFormProps {
  activeLeases: LeaseAgreement[]
  locale: string
  onCreate: (input: CreatePaymentInput) => Promise<PaymentView | null>
}

interface CreatePaymentFormValues {
  leaseId: string
  category: PaymentCategory
  periodLabel: string
  provider: string
  dueAt?: string
  amount?: string
  description?: string
}

function CreatePaymentForm({ activeLeases, locale, onCreate }: CreatePaymentFormProps) {
  const [success, setSuccess] = useState('')
  const {
    register,
    handleSubmit,
    control,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<CreatePaymentFormValues>({
    defaultValues: {
      category: 'RENT',
      periodLabel: currentPeriod,
      provider: '',
      leaseId: '',
    },
  })
  const category = useWatch({ control, name: 'category' })
  const selectedLeaseId = useWatch({ control, name: 'leaseId' })

  const selectedLease = activeLeases.find((lease) => lease.id === selectedLeaseId)
  const submit = async (values: CreatePaymentFormValues) => {
    setSuccess('')
    const result = await onCreate({
      ...values,
      amount:
        values.amount === '' || values.amount === undefined ? undefined : Number(values.amount),
      dueAt: values.dueAt || undefined,
      provider: values.provider ?? '',
    })
    if (result) {
      reset({ category: 'RENT', periodLabel: currentPeriod, provider: '', leaseId: '' })
      setSuccess('Cargo registrado correctamente.')
    }
  }

  return (
    <Card
      aria-label="Registrar un cargo"
      className="scroll-mt-20"
      id="registrar-cargo"
    >
      <CardHeader>
        <div className="flex items-center gap-3">
          <span className="grid size-10 place-items-center bg-[var(--muted)] text-[var(--brand-green)]">
            <CircleDollarSign
              aria-hidden="true"
              size={19}
              strokeWidth={1.8}
            />
          </span>
          <div>
            <h3 className=" text-xl  text-[var(--brand-ink)]">Registrar un cargo</h3>
            <p className="mt-0.5 text-sm text-[var(--text-secondary)]">
              Los cargos de alquiler vencen el día de vencimiento definido en el contrato.
            </p>
          </div>
        </div>
      </CardHeader>
      <CardBody className="space-y-4">
        {success && <Notice kind="success">{success}</Notice>}

        {activeLeases.length ? (
          <form
            className="grid gap-4 md:grid-cols-2 xl:grid-cols-3"
            onSubmit={handleSubmit(submit)}
          >
            <FormSelect
              control={control}
              error={errors.leaseId?.message}
              id="payment-lease"
              label="Contrato"
              name="leaseId"
              rules={{ required: 'Selecciona un contrato vigente.' }}
            >
              <option value="">Selecciona un contrato</option>
              {activeLeases.map((lease) => (
                <option
                  key={lease.id}
                  value={lease.id}
                >
                  {lease.unit.propertyName} · Unidad {lease.unit.number} · {lease.tenant.name}
                </option>
              ))}
            </FormSelect>

            <FormSelect
              control={control}
              id="payment-category"
              label="Tipo de cargo"
              name="category"
              rules={{ required: true }}
            >
              {Object.entries(categoryLabels).map(([value, label]) => (
                <option
                  key={value}
                  value={value}
                >
                  {label}
                </option>
              ))}
            </FormSelect>

            <FormSelect
              control={control}
              error={errors.periodLabel?.message}
              id="payment-period"
              label="Período"
              name="periodLabel"
              rules={{ required: 'Selecciona el período.' }}
            >
              {periodOptions(locale).map((period) => (
                <option
                  key={period.value}
                  value={period.value}
                >
                  {period.label}
                </option>
              ))}
            </FormSelect>

            {category === 'UTILITY' && (
              <FormSelect
                control={control}
                error={errors.provider?.message}
                id="payment-provider"
                label="Servicio"
                name="provider"
                rules={{ required: 'Selecciona el servicio.' }}
              >
                <option value="">Selecciona un servicio</option>
                {Object.entries(providerLabels).map(([value, label]) => (
                  <option
                    key={value}
                    value={value}
                  >
                    {label}
                  </option>
                ))}
              </FormSelect>
            )}

            {category !== 'RENT' && (
              <Input
                error={errors.dueAt?.message}
                id="payment-due-at"
                label="Fecha de vencimiento"
                type="date"
                {...register('dueAt', { required: 'Selecciona la fecha de vencimiento.' })}
              />
            )}

            <Input
              error={errors.amount?.message}
              id="payment-amount"
              label={`Importe (${selectedLease?.currency ?? 'ARS'})`}
              min="0.01"
              placeholder={selectedLease ? String(selectedLease.monthlyRent) : '0'}
              step="0.01"
              type="number"
              {...register('amount', {
                validate: (value) =>
                  category === 'RENT' && !value
                    ? true
                    : Number(value) > 0 || 'Ingresa un importe mayor a cero.',
              })}
            />

            <Input
              id="payment-description"
              label={category === 'UTILITY' ? 'Detalle (opcional)' : 'Descripción (opcional)'}
              placeholder="Nota para el cargo"
              {...register('description')}
            />

            <div className="flex items-end justify-end md:col-span-2 xl:col-span-3">
              <Button
                disabled={isSubmitting}
                type="submit"
              >
                {isSubmitting ? 'Guardando…' : 'Registrar cargo'}
              </Button>
            </div>
          </form>
        ) : (
          <p className="bg-[var(--muted)] p-4 text-sm text-[var(--text-secondary)]">
            Necesitas un contrato vigente antes de registrar cargos.
          </p>
        )}
      </CardBody>
    </Card>
  )
}

interface PaymentCardProps {
  payment: PaymentView
  isOwner: boolean
  locale: string
  onMarkPaid: (id: string, reference?: string) => Promise<PaymentView | null>
  onCancel: (id: string) => Promise<PaymentView | null>
  onUpdate: (id: string, input: UpdatePaymentInput) => Promise<PaymentView | null>
}

function PaymentCard({
  payment,
  isOwner,
  locale,
  onMarkPaid,
  onCancel,
  onUpdate,
}: PaymentCardProps) {
  const [editing, setEditing] = useState(false)
  const [confirmAction, setConfirmAction] = useState<'paid' | 'cancel' | null>(null)
  const [feedback, setFeedback] = useState('')
  const categoryName =
    payment.category === 'UTILITY'
      ? payment.provider || 'Servicio'
      : categoryLabels[payment.category]
  const statusMeta = getPaymentStatusMeta(payment)
  const dueDate = new Intl.DateTimeFormat(locale, { dateStyle: 'medium' }).format(
    new Date(payment.dueAt),
  )

  return (
    <Card className="border-0 border-t border-[var(--border)] bg-transparent p-5 sm:p-6">
      <header className="flex flex-col justify-between gap-3 sm:flex-row sm:items-start">
        <div className="flex gap-3">
          <span className="grid size-10 shrink-0 place-items-center bg-[var(--muted)] text-[var(--brand-green)]">
            <ReceiptText
              aria-hidden="true"
              size={18}
              strokeWidth={1.8}
            />
          </span>
          <div>
            <div className="flex flex-wrap items-center gap-2">
              <h4 className=" text-lg  text-[var(--brand-ink)]">{categoryName}</h4>
              <Badge
                size="sm"
                variant={statusMeta.variant}
              >
                {statusMeta.label}
              </Badge>
            </div>
            <p className="mt-1 text-sm text-[var(--text-secondary)]">
              {payment.propertyName} · Unidad {payment.unitNumber} · {payment.periodLabel}
            </p>
            {isOwner && (
              <p className="mt-1 text-xs text-[var(--text-tertiary)]">{payment.tenant.name}</p>
            )}
            {payment.description && (
              <p className="mt-2 text-sm leading-relaxed text-[var(--text-secondary)]">
                {payment.description}
              </p>
            )}
          </div>
        </div>
        <div className="sm:text-right">
          <p className=" text-2xl leading-none  text-[var(--brand-ink)]">
            {formatCurrency(payment.amount, locale)}
          </p>
          <p
            className={`mt-1 text-xs font-medium ${
              payment.isOverdue ? 'text-[var(--accent-rose)]' : 'text-[var(--text-secondary)]'
            }`}
          >
            Vence {dueDate}
          </p>
        </div>
      </header>

      {editing && (
        <PaymentEditForm
          onCancel={() => setEditing(false)}
          onSave={async (input) => {
            const saved = await onUpdate(payment.id, input)
            if (saved) {
              setEditing(false)
              setFeedback('Cargo actualizado.')
            }
          }}
          payment={payment}
        />
      )}

      {isOwner && payment.status === 'PENDING' && !editing && (
        <footer className="mt-4 flex flex-wrap items-center gap-2 border-t border-[var(--border)] pt-4">
          {confirmAction === 'paid' ? (
            <div
              className="flex flex-wrap items-center gap-2"
              role="group"
              aria-label="Confirmar recepción del pago"
            >
              <span className="text-xs text-[var(--text-secondary)]">
                ¿Confirmas que recibiste este pago?
              </span>
              <Button
                onClick={async () => {
                  const paid = await onMarkPaid(payment.id)
                  if (paid) {
                    setFeedback('Pago marcado como recibido.')
                    setConfirmAction(null)
                  }
                }}
                size="sm"
                type="button"
              >
                Confirmar recepción
              </Button>
              <Button
                onClick={() => setConfirmAction(null)}
                size="sm"
                type="button"
                variant="ghost"
              >
                Volver
              </Button>
            </div>
          ) : (
            <Button
              onClick={() => setConfirmAction('paid')}
              size="sm"
              type="button"
            >
              Marcar recibido
            </Button>
          )}

          <Button
            onClick={() => setEditing(true)}
            size="sm"
            type="button"
            variant="secondary"
          >
            Editar cargo
          </Button>

          {confirmAction === 'cancel' ? (
            <div
              className="flex flex-wrap items-center gap-2"
              role="group"
              aria-label="Cancelar cargo pendiente"
            >
              <span className="text-xs text-[var(--text-secondary)]">
                ¿Cancelar este cargo pendiente?
              </span>
              <Button
                onClick={async () => {
                  const cancelled = await onCancel(payment.id)
                  if (cancelled) {
                    setFeedback('Cargo cancelado.')
                    setConfirmAction(null)
                  }
                }}
                size="sm"
                type="button"
                variant="danger"
              >
                Sí, cancelar
              </Button>
              <Button
                onClick={() => setConfirmAction(null)}
                size="sm"
                type="button"
                variant="ghost"
              >
                Volver
              </Button>
            </div>
          ) : (
            <Button
              onClick={() => setConfirmAction('cancel')}
              size="sm"
              type="button"
              variant="ghost"
            >
              Cancelar cargo
            </Button>
          )}

          {feedback && (
            <p
              className="self-center text-xs font-medium text-[var(--brand-green)]"
              role="status"
            >
              {feedback}
            </p>
          )}
        </footer>
      )}

      {!isOwner && payment.reference && (
        <p className="mt-3 text-xs text-[var(--text-secondary)]">Referencia: {payment.reference}</p>
      )}
    </Card>
  )
}

interface PaymentEditFormProps {
  payment: PaymentView
  onSave: (input: UpdatePaymentInput) => Promise<void>
  onCancel: () => void
}

interface PaymentEditFormValues {
  amount: number | string
  dueAt: string
  description: string
  reference: string
}

function PaymentEditForm({ payment, onSave, onCancel }: PaymentEditFormProps) {
  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<PaymentEditFormValues>({
    defaultValues: {
      amount: payment.amount,
      dueAt: payment.dueAt.slice(0, 10),
      description: payment.description ?? '',
      reference: payment.reference ?? '',
    },
  })
  return (
    <form
      className="mt-4 grid gap-4 border border-[var(--border)] bg-[var(--muted)] p-4 sm:grid-cols-2"
      onSubmit={handleSubmit((values) =>
        onSave({
          amount: Number(values.amount),
          ...(payment.category === 'RENT'
            ? {}
            : { dueAt: new Date(`${values.dueAt}T12:00:00`).toISOString() }),
          description: values.description,
          reference: values.reference,
        }),
      )}
    >
      <Input
        error={errors.amount?.message}
        id={`edit-payment-${payment.id}-amount`}
        label="Importe"
        min="0.01"
        step="0.01"
        type="number"
        {...register('amount', { required: 'Ingresa el importe.', min: 0.01 })}
      />

      {payment.category === 'RENT' ? (
        <div>
          <Input
            disabled
            id={`edit-payment-${payment.id}-due`}
            label="Vencimiento"
            type="date"
            value={payment.dueAt.slice(0, 10)}
          />
          <p className="mt-1.5 text-xs text-[var(--text-secondary)]">
            Se fija al día de vencimiento definido en el contrato.
          </p>
        </div>
      ) : (
        <Input
          error={errors.dueAt?.message}
          id={`edit-payment-${payment.id}-due`}
          label="Vencimiento"
          type="date"
          {...register('dueAt', { required: 'Selecciona una fecha.' })}
        />
      )}

      <Input
        id={`edit-payment-${payment.id}-description`}
        label="Detalle"
        {...register('description')}
      />
      <Input
        id={`edit-payment-${payment.id}-reference`}
        label="Referencia"
        {...register('reference')}
      />

      <div className="flex flex-wrap justify-end gap-2 sm:col-span-2">
        <Button
          onClick={onCancel}
          size="sm"
          type="button"
          variant="ghost"
        >
          Cerrar
        </Button>
        <Button
          disabled={isSubmitting}
          size="sm"
          type="submit"
        >
          {isSubmitting ? 'Guardando…' : 'Guardar cambios'}
        </Button>
      </div>
    </form>
  )
}
