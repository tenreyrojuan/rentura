import type { ReactNode } from 'react'

export interface FieldErrorProps {
  children?: ReactNode
  id?: string
}

export function FieldError({ children, id }: FieldErrorProps) {
  return (
    <span
      className="mt-1.5 block text-xs font-normal text-[var(--accent-rose)]"
      id={id}
      role="alert"
    >
      {children}
    </span>
  )
}
