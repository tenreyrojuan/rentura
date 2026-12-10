import { ClipboardList } from 'lucide-react'
import { useAppContext } from '../../../app/context/useAppContext'
import { EmptyState } from '../../../shared/components/EmptyState'
import { Notice } from '../../../shared/components/ui/Notice'
import { SectionHeader } from '../../../shared/components/ui/SectionHeader'
import { WorkspaceSkeleton } from '../../../shared/components/ui/WorkspaceSkeleton'
import { CreateTicketForm } from '../components/CreateTicketForm'
import { TicketCard } from '../components/TicketCard'
import { buildTicketStats } from '../domain/ticketRules'
import { useMaintenanceTickets } from '../hooks/useMaintenanceTickets'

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

  const stats = buildTicketStats(tickets)

  return (
    <section className="mx-auto max-w-360 space-y-6 px-5 py-8 sm:space-y-8 sm:px-8 lg:px-12">
      <SectionHeader
        as="h1"
        description="Reporta problemas, sigue su estado y revisa los presupuestos asociados."
        title="Mantenimiento"
      >
        {!isOwner && (
          <span className="inline-flex items-center gap-2  text-xs   text-(--brand-green)">
            <ClipboardList
              aria-hidden="true"
              size={15}
              strokeWidth={1.8}
            />
            {stats.total} solicitudes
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
        <aside className="border-l-2 border-(--border-strong) bg-(--muted) p-4 text-sm text-(--text-secondary)">
          <strong className="text-(--brand-forest)">¿Para qué sirven las fotos?</strong> Ayudan a
          explicar el problema antes de una visita y documentar el estado inicial o la reparación.
          Por ahora son opcionales y no se solicitan; podemos agregarlas si te aportan valor.
        </aside>
      )}
    </section>
  )
}
