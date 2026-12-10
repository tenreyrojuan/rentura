import { LoaderCircle } from 'lucide-react'

export interface SpinnerProps {
  size?: number
  className?: string
  label?: string
}

export function Spinner({ size = 16, className = '', label }: SpinnerProps) {
  return (
    <span
      className={`inline-flex items-center gap-2 ${className}`}
      role="status"
    >
      <LoaderCircle
        aria-hidden="true"
        className="animate-spin"
        size={size}
      />
      {label && <span className="text-sm text-[var(--text-secondary)]">{label}</span>}
    </span>
  )
}
