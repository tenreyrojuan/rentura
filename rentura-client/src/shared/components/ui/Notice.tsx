import type { ComponentPropsWithRef } from 'react'

const styles = {
  error: 'border-(--accent-rose)/35 bg-(--accent-rose-soft) text-(--accent-rose)',
  info: 'border-(--border-strong) bg-(--muted) text-(--text-secondary)',
  success: 'border-(--brand-green)/40 bg-(--muted) text-(--brand-forest)',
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
