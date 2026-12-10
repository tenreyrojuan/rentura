import type { ReactNode } from 'react'

export interface SectionHeaderProps {
  title?: ReactNode
  description?: ReactNode
  children?: ReactNode
  className?: string
  as?: 'h1' | 'h2' | 'h3' | 'h4'
}

export function SectionHeader({
  title,
  description,
  children,
  className = '',
  as: Heading = 'h2',
}: SectionHeaderProps) {
  return (
    <header className={className}>
      <div className="flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
        <div>
          {title && (
            <Heading className="font-display text-3xl font-medium leading-[1.08] tracking-[-0.025em] text-[var(--brand-ink)] sm:text-4xl">
              {title}
            </Heading>
          )}
          {description && (
            <p className="mt-3 max-w-2xl text-sm leading-relaxed text-[var(--text-secondary)]">
              {description}
            </p>
          )}
        </div>
        {children && <div className="flex flex-wrap items-center gap-2">{children}</div>}
      </div>
    </header>
  )
}
