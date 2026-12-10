import type { StatTone } from '../types'

const toneColors: Record<StatTone, string> = {
  green: 'text-[var(--brand-forest)]',
  amber: 'text-[var(--accent-amber)]',
  rose: 'text-[var(--accent-rose)]',
}

export interface StatCardProps {
  label: string
  value: string
  trend: string
  tone: StatTone
}

export function StatCard({ label, value, trend, tone }: StatCardProps) {
  return (
    <article className="border-b border-[var(--border)] px-0 py-6 sm:border-r sm:px-6 sm:first:pl-0 sm:last:border-r-0 xl:border-b-0">
      <div className="flex items-baseline justify-between gap-3">
        <p className="text-sm text-[var(--text-tertiary)]">{label}</p>
      </div>
      <strong className="font-display tabular-nums mt-3 block text-[2.15rem] font-medium leading-none tracking-[-0.02em] text-[var(--brand-ink)]">
        {value}
      </strong>
      <p className={`mt-3 text-sm ${toneColors[tone] ?? 'text-[var(--text-secondary)]'}`}>
        {trend}
      </p>
    </article>
  )
}
