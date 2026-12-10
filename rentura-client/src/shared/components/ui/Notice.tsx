import type { ComponentPropsWithRef } from 'react'

const styles = {
  error: 'border-[var(--accent-rose)]/35 bg-[var(--accent-rose-soft)] text-[var(--accent-rose)]',
  info: 'border-[var(--border-strong)] bg-[var(--muted)] text-[var(--text-secondary)]',
  success: 'border-[var(--brand-green)]/40 bg-[var(--muted)] text-[var(--brand-forest)]',
} as const

export type NoticeKind = keyof typeof styles

export interface NoticeProps extends ComponentPropsWithRef<'p'> {
  kind?: NoticeKind
}

export function Notice({ children, kind = 'info', className = '', ref, ...props }: NoticeProps) {
  return (
    <p
      className={`rounded-lg border px-4 py-3 text-sm ${styles[kind]} ${className}`}
      ref={ref}
      role={kind === 'error' ? 'alert' : 'status'}
      {...props}
    >
      {children}
    </p>
  )
}
