import type { ReactNode } from 'react'

export interface HeaderProps {
  title: ReactNode
  subtitle?: ReactNode
}

function Header({ title, subtitle }: HeaderProps) {
  return (
    <header className="flex flex-col gap-2 border-b border-t border-[var(--border)] py-7">
      <h1 className="font-display text-3xl font-medium tracking-[-0.025em] text-[var(--brand-ink)] sm:text-4xl">
        {title}
      </h1>
      {subtitle && (
        <p className="max-w-2xl text-sm leading-6 text-[var(--text-secondary)] sm:text-[15px]">
          {subtitle}
        </p>
      )}
    </header>
  )
}

export default Header
