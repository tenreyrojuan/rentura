export function Notice({ children, kind = 'info', className = '' }) {
  const styles = {
    error: 'border-[var(--accent-rose)]/35 bg-[var(--accent-rose-soft)] text-[var(--accent-rose)]',
    info: 'border-[var(--border-strong)] bg-[var(--muted)] text-[var(--text-secondary)]',
    success: 'border-[var(--brand-green)]/40 bg-[var(--muted)] text-[var(--brand-forest)]',
  }
  return (
    <p
      className={`rounded-lg border px-4 py-3 text-sm ${styles[kind]} ${className}`}
      role={kind === 'error' ? 'alert' : 'status'}
    >
      {children}
    </p>
  )
}
