import { useState } from 'react'
import { Wrench } from 'lucide-react'
import { Badge } from '../../../shared/components/ui/Badge'
import { Button } from '../../../shared/components/ui/Button'
import { Notice } from '../../../shared/components/ui/Notice'
import {
  categoryLabels,
  priorityBadge,
  priorityLabels,
  statusBadge,
  statusLabels,
} from '../domain/ticketMetadata'
import {
  formatTicketDate,
  getAllowedStatusTransitions,
  isTicketEditable,
} from '../domain/ticketRules'
import type {
  AddQuoteInput,
  MaintenanceTicketView,
  QuoteDecision,
  UpdateTicketStatusValue,
} from '../types'
import { AddQuoteForm } from './AddQuoteForm'
import { TicketQuotesSection } from './TicketQuotesSection'

export interface TicketCardProps {
  ticket: MaintenanceTicketView
  isOwner: boolean
  locale: string
  onAddQuote: (ticketId: string, input: AddQuoteInput) => Promise<boolean>
  onDecideQuote: (quoteId: string, decision: QuoteDecision) => Promise<boolean>
  onUpdateStatus: (ticketId: string, status: UpdateTicketStatusValue) => Promise<boolean>
}

export function TicketCard({
  ticket,
  isOwner,
  locale,
  onAddQuote,
  onDecideQuote,
  onUpdateStatus,
}: TicketCardProps) {
  const [showQuoteForm, setShowQuoteForm] = useState(false)
  const [notice, setNotice] = useState('')
  const editable = isTicketEditable(ticket.status)
  const transitions = getAllowedStatusTransitions(ticket.status)

  async function run(action: () => Promise<boolean>, successMessage: string) {
    const result = await action()
    if (result) {
      setNotice(successMessage)
      setShowQuoteForm(false)
    }
  }

  return (
    <article className="border border-(--border) bg-(--surface) p-5 sm:p-6">
      <header className="flex flex-col justify-between gap-3 sm:flex-row sm:items-start">
        <div className="flex gap-3">
          <span className="grid size-10 shrink-0 place-items-center bg-(--muted) text-(--brand-green)">
            <Wrench
              aria-hidden="true"
              size={18}
              strokeWidth={1.8}
            />
          </span>
          <div>
            <h3 className=" text-xl  text-(--brand-ink)">{ticket.title}</h3>
            <p className="mt-1 text-xs text-(--text-secondary)">
              {ticket.unit.propertyName} · Unidad {ticket.unit.number} ·{' '}
              {formatTicketDate(ticket.createdAt, locale)}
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
      <p className="mt-4 whitespace-pre-wrap text-sm leading-relaxed text-(--text-secondary)">
        {ticket.description}
      </p>

      <TicketQuotesSection
        isOwner={isOwner}
        locale={locale}
        onDecision={(quoteId, decision) =>
          run(
            () => onDecideQuote(quoteId, decision),
            decision === 'APPROVED' ? 'Presupuesto aprobado.' : 'Presupuesto rechazado.',
          )
        }
        quotes={ticket.quotes}
      />

      {isOwner && (
        <footer className="mt-5 flex flex-wrap items-center gap-2 border-t border-(--border) pt-4">
          {editable && (
            <>
              <Button
                onClick={() => setShowQuoteForm((current) => !current)}
                size="sm"
                variant="secondary"
              >
                {showQuoteForm ? 'Cerrar presupuesto' : 'Agregar presupuesto'}
              </Button>
              {transitions.map((transition) => (
                <Button
                  key={transition.status}
                  onClick={() =>
                    run(
                      () => onUpdateStatus(ticket.id, transition.status),
                      transition.successMessage,
                    )
                  }
                  size="sm"
                  variant="ghost"
                >
                  {transition.label}
                </Button>
              ))}
            </>
          )}
          {notice && <Notice kind="success">{notice}</Notice>}
        </footer>
      )}
      {showQuoteForm && (
        <AddQuoteForm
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
