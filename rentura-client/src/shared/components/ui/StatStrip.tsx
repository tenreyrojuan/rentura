import type { ReactNode } from 'react'

export interface StatStripItem {
  label: string
  value: ReactNode
  hint?: ReactNode
}

export interface StatStripProps {
  items: readonly StatStripItem[]
  label?: string
  className?: string
}

export function StatStrip({ items, label = 'Resumen', className = '' }: StatStripProps) {
  return (
    <section
      aria-label={label}
      className={`grid border-y border-[var(--border)] sm:auto-cols-fr sm:grid-flow-col ${className}`}
    >
      {items.map((item) => (
        <article
          className="border-b border-[var(--border)] py-5 last:border-b-0 sm:border-b-0 sm:border-r sm:px-6 sm:first:pl-0 sm:last:border-r-0 sm:last:pr-0"
          key={item.label}
        >
          <p className="text-xs text-[var(--text-tertiary)]">{item.label}</p>
          <strong className="mt-3 block text-[2rem] leading-none text-[var(--brand-ink)]">
            {item.value}
          </strong>
          {item.hint && <p className="mt-2 text-xs text-[var(--text-tertiary)]">{item.hint}</p>}
        </article>
      ))}
    </section>
  )
}
