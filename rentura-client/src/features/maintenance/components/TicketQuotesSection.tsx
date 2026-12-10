import { QuoteCard } from './QuoteCard'
import type { QuoteDecision, TicketQuoteView } from '../types'

export interface TicketQuotesSectionProps {
  quotes: TicketQuoteView[]
  isOwner: boolean
  locale: string
  onDecision: (quoteId: string, decision: QuoteDecision) => Promise<void>
}

export function TicketQuotesSection({
  quotes,
  isOwner,
  locale,
  onDecision,
}: TicketQuotesSectionProps) {
  if (quotes.length === 0) return null

  return (
    <section
      aria-label="Presupuestos"
      className="mt-5 space-y-3"
    >
      <h4 className="text-sm font-semibold text-(--brand-ink)">Presupuestos</h4>
      {quotes.map((quote) => (
        <QuoteCard
          isOwner={isOwner}
          key={quote.id}
          locale={locale}
          onDecision={(decision) => onDecision(quote.id, decision)}
          quote={quote}
        />
      ))}
    </section>
  )
}
