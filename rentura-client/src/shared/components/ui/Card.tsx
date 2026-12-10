import type { ComponentPropsWithRef, ReactNode } from 'react'

export type CardProps = ComponentPropsWithRef<'div'>

export function Card({ className = '', children, ref, ...props }: CardProps) {
  return (
    <div
      className={`
        rounded-xl border border-[var(--border)] bg-[var(--surface)]
        ${className}
      `}
      ref={ref}
      {...props}
    >
      {children}
    </div>
  )
}

export interface CardSectionProps {
  className?: string
  children?: ReactNode
}

export function CardHeader({ className = '', children }: CardSectionProps) {
  return <div className={`border-b border-[var(--border)] px-5 py-4 ${className}`}>{children}</div>
}

export function CardBody({ className = '', children }: CardSectionProps) {
  return <div className={`p-5 sm:p-6 ${className}`}>{children}</div>
}

export function CardFooter({ className = '', children }: CardSectionProps) {
  return <div className={`border-t border-[var(--border)] px-5 py-4 ${className}`}>{children}</div>
}
