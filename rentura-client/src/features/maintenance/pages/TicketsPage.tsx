import { useState } from 'react'
import { BadgeCheck, CirclePlus, ClipboardList, Wrench } from 'lucide-react'
import { useForm, useWatch } from 'react-hook-form'
import { Badge, type BadgeVariant } from '../../../shared/components/ui/Badge'
import { Button } from '../../../shared/components/ui/Button'
import { Card, CardBody, CardHeader } from '../../../shared/components/ui/Card'
import { Input } from '../../../shared/components/ui/Input'
import { Notice } from '../../../shared/components/ui/Notice'
import { FormSelect } from '../../../shared/components/ui/Select'
import { SectionHeader } from '../../../shared/components/ui/SectionHeader'
import { Spinner } from '../../../shared/components/ui/Spinner'
import { Textarea } from '../../../shared/components/ui/Textarea'
import { EmptyState } from '../../../shared/components/EmptyState'
import { WorkspaceSkeleton } from '../../../shared/components/ui/WorkspaceSkeleton'
import { useAppContext } from '../../../app/context/useAppContext'
import { formatCurrency } from '../../../shared/i18n/locale'
import { useMaintenanceTickets } from '../hooks/useMaintenanceTickets'
import type {
  AddQuoteInput,
  CreateTicketInput,
  MaintenanceCategory,
  MaintenanceTicketView,
  MaintenanceUnitView,
  QuoteDecision,
  TicketPriority,
  TicketQuoteView,
  TicketStatus,
  UpdateTicketStatusValue,
} from '../types'

const statusLabels: Record<TicketStatus, string> = {
  OPEN: 'Nuevo',
  IN_PROGRESS: 'En progreso',
  WAITING_QUOTE: 'Presupuesto solicitado',
  APPROVED: 'Presupuesto aprobado',
  RESOLVED: 'Resuelto',
  CANCELLED: 'Cancelado',
}

const categoryLabels: Record<MaintenanceCategory, string> = {
  PLUMBING: 'Plomería',
  ELECTRICAL: 'Electricidad',
  GAS: 'Gas',
  CLIMATE_CONTROL: 'Climatización',
  STRUCTURE: 'Estructura',
  APPLIANCE: 'Electrodomésticos',
  COMMON_AREA: 'Espacios comunes',
  OTHER: 'Otro',
}

const priorityLabels: Record<TicketPriority, string> = {
  LOW: 'Baja',
  NORMAL: 'Normal',
  HIGH: 'Alta',
  EMERGENCY: 'Emergencia',
}

const statusBadge: Record<TicketStatus, BadgeVariant> = {
  OPEN: 'green',
  IN_PROGRESS: 'amber',
  WAITING_QUOTE: 'amber',
  APPROVED: 'green',
  RESOLVED: 'slate',
  CANCELLED: 'rose',
}

const priorityBadge: Record<TicketPriority, BadgeVariant> = {
  LOW: 'slate',
  NORMAL: 'slate',
  HIGH: 'amber',
  EMERGENCY: 'rose',
}

export function TicketsPage() {
  const { user, locale } = useAppContext()
  const isOwner = user?.role === 'OWNER'
  const {
    tickets,
    requestableUnits,
    loading,
    error,
    actionError,
    createTicket,
    addQuote,
    decideQuote,
    updateStatus,
  } = useMaintenanceTickets()

  if (loading) {
    return <WorkspaceSkeleton label="Cargando solicitudes…" />
  }

  return (
    <section className="mx-auto max-w-[1440px] space-y-6 px-5 py-8 sm:space-y-8 sm:px-8 lg:px-12">
      <SectionHeader
        as="h1"
        description="Reporta problemas, sigue su estado y revisa los presupuestos asociados."
        title="Mantenimiento"
      >
        {!isOwner && (
          <span className="inline-flex items-center gap-2  text-xs   text-[var(--brand-green)]">
            <ClipboardList
              aria-hidden="true"
              size={15}
              strokeWidth={1.8}
            />
            {tickets.length} solicitudes
          </span>
        )}
      </SectionHeader>

      {!isOwner && (
        <CreateTicketForm
          loading={loading}
          onCreate={createTicket}
          requestableUnits={requestableUnits}
        />
      )}

      {actionError && <Notice kind="error">{actionError}</Notice>}
      {error && <Notice kind="error">{error}</Notice>}

      {tickets.length ? (
        <div className="space-y-3">
          {tickets.map((ticket) => (
            <TicketCard
              isOwner={isOwner}
              key={ticket.id}
              locale={locale}
              onAddQuote={addQuote}
              onDecideQuote={decideQuote}
              onUpdateStatus={updateStatus}
              ticket={ticket}
            />
          ))}
        </div>
      ) : (
        <EmptyState
          description={
            isOwner
              ? 'Cuando haya un reporte de mantenimiento, aparecerá aquí.'
              : 'Todavía no tienes solicitudes de mantenimiento.'
          }
          title="No hay tickets para mostrar"
        />
      )}

      {!isOwner && (
        <aside className="border-l-2 border-[var(--border-strong)] bg-[var(--muted)] p-4 text-sm text-[var(--text-secondary)]">
          <strong className="text-[var(--brand-forest)]">¿Para qué sirven las fotos?</strong> Ayudan
          a explicar el problema antes de una visita y documentar el estado inicial o la reparación.
          Por ahora son opcionales y no se solicitan; podemos agregarlas si te aportan valor.
        </aside>
      )}
    </section>
  )
}

interface CreateTicketFormProps {
  requestableUnits: MaintenanceUnitView[]
  loading: boolean
  onCreate: (input: CreateTicketInput) => Promise<boolean>
}

interface CreateTicketFormValues {
  unitId: string
  title: string
  category: MaintenanceCategory
  priority: TicketPriority
  description: string
}

function CreateTicketForm({ requestableUnits, loading, onCreate }: CreateTicketFormProps) {
  const [success, setSuccess] = useState('')
  const {
    register,
    handleSubmit,
    control,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<CreateTicketFormValues>({
    defaultValues: { category: 'OTHER', priority: 'NORMAL' },
  })
  const selectedPriority = useWatch({ control, name: 'priority' })

  const submit = async (values: CreateTicketFormValues) => {
    setSuccess('')
    const created = await onCreate(values)
    if (created) {
      reset()
      setSuccess('Solicitud creada. Puedes seguir su estado en esta página.')
    }
  }

  return (
    <Card>
      <CardHeader>
        <div className="flex items-center gap-3">
          <span className="grid size-10 place-items-center bg-[var(--muted)] text-[var(--brand-green)]">
            <CirclePlus
              aria-hidden="true"
              size={19}
              strokeWidth={1.8}
            />
          </span>
          <div>
            <h3 className=" text-xl  text-[var(--brand-ink)]">Crear solicitud</h3>
            <p className="mt-0.5 text-sm text-[var(--text-secondary)]">
              Describe el problema para que el propietario pueda revisarlo.
            </p>
          </div>
        </div>
      </CardHeader>
      <CardBody>
        {loading ? (
          <Spinner label="Cargando unidades disponibles…" />
        ) : requestableUnits.length ? (
          <form
            className="grid gap-4 md:grid-cols-2"
            onSubmit={handleSubmit(submit)}
          >
            <FormSelect
              control={control}
              error={errors.unitId?.message}
              id="ticket-unit"
              label="Unidad"
              name="unitId"
              rules={{ required: 'Selecciona la unidad.' }}
            >
              <option value="">Selecciona una unidad</option>
              {requestableUnits.map((unit) => (
                <option
                  key={unit.id}
                  value={unit.id}
                >
                  {unit.propertyName} · Unidad {unit.number}
                </option>
              ))}
            </FormSelect>

            <Input
              error={errors.title?.message}
              id="ticket-title"
              label="¿Qué necesita atención?"
              placeholder="Ej.: pérdida debajo de la pileta"
              {...register('title', {
                required: 'Escribe un título.',
                maxLength: { value: 120, message: 'Máximo 120 caracteres.' },
              })}
            />

            <FormSelect
              control={control}
              id="ticket-category"
              label="Categoría"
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

            <div>
              <FormSelect
                control={control}
                id="ticket-priority"
                label="Prioridad"
                name="priority"
                rules={{ required: true }}
              >
                {Object.entries(priorityLabels).map(([value, label]) => (
                  <option
                    key={value}
                    value={value}
                  >
                    {label}
                  </option>
                ))}
              </FormSelect>
              {selectedPriority === 'EMERGENCY' ? (
                <p
                  className="mt-1.5 text-xs font-medium text-[var(--accent-rose)]"
                  role="note"
                >
                  Si hay peligro inmediato para personas, contacta a los servicios de emergencia;
                  Rentura no es un canal de emergencia.
                </p>
              ) : (
                <p className="mt-1.5 text-xs text-[var(--text-tertiary)]">
                  Reserva “Emergencia” para riesgos inmediatos para personas o propiedad.
                </p>
              )}
            </div>

            <div className="md:col-span-2">
              <Textarea
                error={errors.description?.message}
                id="ticket-description"
                label="Descripción"
                placeholder="Cuéntanos cuándo comenzó y qué observaste."
                {...register('description', {
                  required: 'Agrega una descripción.',
                  maxLength: { value: 2000, message: 'Máximo 2.000 caracteres.' },
                })}
              />
            </div>

            <div className="flex flex-wrap items-center justify-between gap-3 md:col-span-2">
              {success ? <Notice kind="success">{success}</Notice> : <span />}
              <Button
                disabled={isSubmitting}
                type="submit"
              >
                {isSubmitting ? 'Enviando…' : 'Enviar solicitud'}
              </Button>
            </div>
          </form>
        ) : (
          <p className="bg-[var(--muted)] p-4 text-sm text-[var(--text-secondary)]">
            No encontramos una unidad con contrato activo asociada a tu cuenta. Contacta al
            propietario para que vincule tu acceso.
          </p>
        )}
      </CardBody>
    </Card>
  )
}

interface TicketCardProps {
  ticket: MaintenanceTicketView
  isOwner: boolean
  locale: string
  onAddQuote: (ticketId: string, input: AddQuoteInput) => Promise<boolean>
  onDecideQuote: (quoteId: string, decision: QuoteDecision) => Promise<boolean>
  onUpdateStatus: (ticketId: string, status: UpdateTicketStatusValue) => Promise<boolean>
}

function TicketCard({
  ticket,
  isOwner,
  locale,
  onAddQuote,
  onDecideQuote,
  onUpdateStatus,
}: TicketCardProps) {
  const [showQuoteForm, setShowQuoteForm] = useState(false)
  const [notice, setNotice] = useState('')

  async function run(action: () => Promise<boolean>, successMessage: string) {
    const result = await action()
    if (result) {
      setNotice(successMessage)
      setShowQuoteForm(false)
    }
  }

  return (
    <article className="border border-[var(--border)] bg-[var(--surface)] p-5 sm:p-6">
      <header className="flex flex-col justify-between gap-3 sm:flex-row sm:items-start">
        <div className="flex gap-3">
          <span className="grid size-10 shrink-0 place-items-center bg-[var(--muted)] text-[var(--brand-green)]">
            <Wrench
              aria-hidden="true"
              size={18}
              strokeWidth={1.8}
            />
          </span>
          <div>
            <h3 className=" text-xl  text-[var(--brand-ink)]">{ticket.title}</h3>
            <p className="mt-1 text-xs text-[var(--text-secondary)]">
              {ticket.unit.propertyName} · Unidad {ticket.unit.number} ·{' '}
              {new Intl.DateTimeFormat(locale, { dateStyle: 'medium' }).format(
                new Date(ticket.createdAt),
              )}
            </p>
            <div className="mt-2 flex flex-wrap gap-2">
              <Badge
                size="sm"
                variant="green"
              >
                {categoryLabels[ticket.category]}
              </Badge>
              <Badge
                size="sm"
                variant={priorityBadge[ticket.priority]}
              >
                Prioridad: {priorityLabels[ticket.priority]}
              </Badge>
            </div>
          </div>
        </div>
        <Badge variant={statusBadge[ticket.status]}>{statusLabels[ticket.status]}</Badge>
      </header>
      <p className="mt-4 whitespace-pre-wrap text-sm leading-relaxed text-[var(--text-secondary)]">
        {ticket.description}
      </p>

      {ticket.quotes.length > 0 && (
        <section
          aria-label="Presupuestos"
          className="mt-5 space-y-3"
        >
          <h4 className="text-sm font-semibold text-[var(--brand-ink)]">Presupuestos</h4>
          {ticket.quotes.map((quote) => (
            <QuoteCard
              isOwner={isOwner}
              key={quote.id}
              locale={locale}
              onDecision={(decision) =>
                run(
                  () => onDecideQuote(quote.id, decision),
                  decision === 'APPROVED' ? 'Presupuesto aprobado.' : 'Presupuesto rechazado.',
                )
              }
              quote={quote}
            />
          ))}
        </section>
      )}

      {isOwner && (
        <footer className="mt-5 flex flex-wrap items-center gap-2 border-t border-[var(--border)] pt-4">
          {ticket.status !== 'RESOLVED' && ticket.status !== 'CANCELLED' && (
            <>
              <Button
                onClick={() => setShowQuoteForm((current) => !current)}
                size="sm"
                variant="secondary"
              >
                {showQuoteForm ? 'Cerrar presupuesto' : 'Agregar presupuesto'}
              </Button>
              {ticket.status === 'OPEN' && (
                <Button
                  onClick={() =>
                    run(() => onUpdateStatus(ticket.id, 'IN_PROGRESS'), 'Ticket iniciado.')
                  }
                  size="sm"
                  variant="ghost"
                >
                  Iniciar atención
                </Button>
              )}
              {(ticket.status === 'IN_PROGRESS' || ticket.status === 'APPROVED') && (
                <Button
                  onClick={() =>
                    run(
                      () => onUpdateStatus(ticket.id, 'RESOLVED'),
                      'Ticket marcado como resuelto.',
                    )
                  }
                  size="sm"
                  variant="ghost"
                >
                  Marcar resuelto
                </Button>
              )}
            </>
          )}
          {notice && <Notice kind="success">{notice}</Notice>}
        </footer>
      )}
      {showQuoteForm && (
        <QuoteForm
          onCancel={() => setShowQuoteForm(false)}
          onSubmit={(values) =>
            run(
              () => onAddQuote(ticket.id, { ...values, amount: Number(values.amount) }),
              'Presupuesto agregado al ticket.',
            )
          }
        />
      )}
    </article>
  )
}

interface QuoteCardProps {
  quote: TicketQuoteView
  isOwner: boolean
  locale: string
  onDecision: (decision: QuoteDecision) => Promise<void>
}

function QuoteCard({ quote, isOwner, locale, onDecision }: QuoteCardProps) {
  return (
    <article className="border border-[var(--border)] bg-[var(--elevated)] p-4">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <p className="font-semibold text-[var(--brand-ink)]">{quote.vendor}</p>
          {quote.notes && (
            <p className="mt-1 text-sm text-[var(--text-secondary)]">{quote.notes}</p>
          )}
          <p className="mt-2 text-xs text-[var(--text-tertiary)]">
            Estado: {quote.status.toLowerCase()}
          </p>
        </div>
        <p className="text-lg font-semibold text-[var(--brand-forest)]">
          {formatCurrency(quote.amount, locale)}
        </p>
      </div>
      {quote.status === 'APPROVED' && (
        <p className="mt-3 inline-flex items-center gap-1.5 text-xs font-semibold text-[var(--brand-green)]">
          <BadgeCheck
            aria-hidden="true"
            size={15}
            strokeWidth={2}
          />{' '}
          Aprobado por el propietario
        </p>
      )}
      {isOwner && quote.status === 'PENDING' && (
        <div className="mt-4 flex flex-wrap gap-2">
          <Button
            onClick={() => onDecision('APPROVED')}
            size="sm"
          >
            Aprobar presupuesto
          </Button>
          <Button
            onClick={() => onDecision('REJECTED')}
            size="sm"
            variant="secondary"
          >
            Rechazar
          </Button>
        </div>
      )}
    </article>
  )
}

interface QuoteFormValues {
  vendor: string
  amount: string
  notes?: string
}

interface QuoteFormProps {
  onSubmit: (values: QuoteFormValues) => Promise<void>
  onCancel: () => void
}

function QuoteForm({ onSubmit, onCancel }: QuoteFormProps) {
  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<QuoteFormValues>()
  return (
    <form
      className="mt-4 border border-[var(--border)] bg-[var(--canvas)] p-4"
      onSubmit={handleSubmit(onSubmit)}
    >
      <h4 className="mb-3 text-sm font-semibold text-[var(--brand-ink)]">Agregar presupuesto</h4>
      <div className="grid gap-3 sm:grid-cols-2">
        <Input
          error={errors.vendor?.message}
          label="Proveedor"
          placeholder="Nombre del proveedor"
          {...register('vendor', { required: 'Indica quién realizó el presupuesto.' })}
        />
        <Input
          error={errors.amount?.message}
          label="Importe (ARS)"
          min="0.01"
          placeholder="0"
          step="0.01"
          type="number"
          {...register('amount', {
            required: 'Indica el importe.',
            min: { value: 0.01, message: 'El importe debe ser mayor a cero.' },
          })}
        />
      </div>
      <div className="mt-3">
        <Textarea
          label="Detalle (opcional)"
          {...register('notes')}
        />
      </div>
      <div className="mt-3 flex justify-end gap-2">
        <Button
          onClick={onCancel}
          type="button"
          variant="ghost"
        >
          Cancelar
        </Button>
        <Button
          disabled={isSubmitting}
          type="submit"
        >
          Guardar presupuesto
        </Button>
      </div>
    </form>
  )
}
