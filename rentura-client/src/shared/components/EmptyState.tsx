import type { ReactNode } from 'react'

export interface EmptyStateProps {
  title: ReactNode
  description?: ReactNode
  children?: ReactNode
  className?: string
}

export function EmptyState({ title, description, children, className = '' }: EmptyStateProps) {
  return (
    <div
      className={`border border-dashed border-(--border-strong) bg-transparent px-5 py-10 ${className}`}
    >
      <h3 className="text-xl font-semibold text-(--brand-forest)">{title}</h3>
      {description && (
        <p className="mt-1 max-w-md text-sm leading-relaxed text-(--text-secondary)">
          {description}
        </p>
      )}
      {children && <div className="mt-4">{children}</div>}
    </div>
  )
}
