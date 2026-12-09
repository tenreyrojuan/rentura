import { forwardRef } from 'react'

export const Card = forwardRef(function Card({ className = '', children, ...props }, ref) {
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
})

export function CardHeader({ className = '', children }) {
  return <div className={`border-b border-[var(--border)] px-5 py-4 ${className}`}>{children}</div>
}

export function CardBody({ className = '', children }) {
  return <div className={`p-5 sm:p-6 ${className}`}>{children}</div>
}

export function CardFooter({ className = '', children }) {
  return <div className={`border-t border-[var(--border)] px-5 py-4 ${className}`}>{children}</div>
}
