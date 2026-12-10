import type { ReactNode } from 'react'

const variants = {
  forest: 'bg-(--brand-forest) text-white border-(--brand-forest)',
  green: 'bg-transparent text-(--brand-forest) border-(--brand-green)/25',
  amber: 'bg-transparent text-(--accent-amber) border-(--accent-amber)/35',
  rose: 'bg-transparent text-(--accent-rose) border-(--accent-rose)/35',
  slate: 'bg-transparent text-(--text-secondary) border-(--border-strong)',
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
