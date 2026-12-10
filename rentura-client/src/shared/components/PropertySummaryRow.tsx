import type { ReactNode } from 'react'
import { Building2 } from 'lucide-react'

export interface PropertySummaryMetric {
  label: string
  value: ReactNode
  detail?: ReactNode
}

export interface PropertySummaryRowProps {
  name: string
  address: string
  statusLabel?: string
  statusTone?: 'active' | 'inactive'
  metrics: readonly PropertySummaryMetric[]
  actions?: ReactNode
  className?: string
}

export function PropertySummaryRow({
  name,
  address,
  statusLabel,
  statusTone = 'active',
  metrics,
  actions,
  className = '',
}: PropertySummaryRowProps) {
  return (
    <article
      className={`grid min-w-0 gap-x-8 gap-y-4 py-5 sm:grid-cols-[minmax(0,1fr)_minmax(17rem,0.9fr)] ${className}`}
    >
      <header className="flex min-w-0 items-start gap-3">
        <span className="grid size-10 shrink-0 place-items-center rounded-lg bg-[var(--muted)] text-[var(--brand-green)]">
          <Building2
            aria-hidden="true"
            size={18}
            strokeWidth={1.8}
          />
        </span>
        <div className="min-w-0">
          <div className="flex flex-wrap items-center gap-x-3 gap-y-1">
            <h3 className="font-display text-lg font-medium leading-tight text-[var(--brand-ink)]">
              {name}
            </h3>
            {statusLabel && (
              <span className="inline-flex items-center gap-1.5 text-xs text-[var(--text-secondary)]">
                <span
                  aria-hidden="true"
                  className={`size-2 rounded-full ${
                    statusTone === 'active'
                      ? 'bg-[var(--brand-green)]'
                      : 'bg-[var(--border-strong)]'
                  }`}
                />
                {statusLabel}
              </span>
            )}
          </div>
          <p className="mt-1 text-sm leading-5 text-[var(--text-secondary)]">{address}</p>
        </div>
      </header>

      <dl className="grid grid-cols-3 gap-3 sm:gap-4">
        {metrics.map((metric) => (
          <div
            className="min-w-0"
            key={metric.label}
          >
            <dt className="text-xs text-[var(--text-tertiary)]">{metric.label}</dt>
            <dd className="mt-1 truncate text-sm font-semibold tabular-nums text-[var(--brand-ink)]">
              {metric.value}
            </dd>
            {metric.detail && (
              <dd className="mt-0.5 truncate text-xs text-[var(--text-secondary)]">
                {metric.detail}
              </dd>
            )}
          </div>
        ))}
      </dl>

      {actions && (
        <footer className="flex flex-wrap items-center gap-2 border-t border-[var(--border)] pt-4 sm:col-span-2">
          {actions}
        </footer>
      )}
    </article>
  )
}
