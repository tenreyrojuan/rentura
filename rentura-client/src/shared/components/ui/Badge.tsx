import type { ReactNode } from 'react'

const variants = {
  forest: 'bg-[var(--brand-forest)] text-white border-[var(--brand-forest)]',
  green: 'bg-transparent text-[var(--brand-forest)] border-[var(--brand-green)]/25',
  amber: 'bg-transparent text-[var(--accent-amber)] border-[var(--accent-amber)]/35',
  rose: 'bg-transparent text-[var(--accent-rose)] border-[var(--accent-rose)]/35',
  slate: 'bg-transparent text-[var(--text-secondary)] border-[var(--border-strong)]',
} as const

const sizes = {
  sm: 'px-1.5 py-0.5 text-xs',
  md: 'px-2 py-1 text-xs',
} as const

export type BadgeVariant = keyof typeof variants
export type BadgeSize = keyof typeof sizes

export interface BadgeProps {
  variant?: BadgeVariant
  size?: BadgeSize
  className?: string
  children?: ReactNode
}

export function Badge({ variant = 'slate', size = 'md', className = '', children }: BadgeProps) {
  return (
    <span
      className={`
        inline-flex items-center rounded-[2px] border font-semibold
        ${variants[variant]} ${sizes[size]} ${className}
      `}
    >
      {children}
    </span>
  )
}
