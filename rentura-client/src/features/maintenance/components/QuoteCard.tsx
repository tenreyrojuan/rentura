import { BadgeCheck } from 'lucide-react'
import { Button } from '../../../shared/components/ui/Button'
import { formatCurrency } from '../../../shared/i18n/locale'
import type { QuoteDecision, TicketQuoteView } from '../types'

export interface QuoteCardProps {
  quote: TicketQuoteView
  isOwner: boolean
  locale: string
  onDecision: (decision: QuoteDecision) => Promise<void>
}

export function QuoteCard({ quote, isOwner, locale, onDecision }: QuoteCardProps) {
  return (
    <article className="border border-(--border) bg-(--elevated) p-4">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <p className="font-semibold text-(--brand-ink)">{quote.vendor}</p>
          {quote.notes && <p className="mt-1 text-sm text-(--text-secondary)">{quote.notes}</p>}
          <p className="mt-2 text-xs text-(--text-tertiary)">
            Estado: {quote.status.toLowerCase()}
          </p>
        </div>
        <p className="text-lg font-semibold text-(--brand-forest)">
          {formatCurrency(quote.amount, locale)}
        </p>
      </div>
      {quote.status === 'APPROVED' && (
        <p className="mt-3 inline-flex items-center gap-1.5 text-xs font-semibold text-(--brand-green)">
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
