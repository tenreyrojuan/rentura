import { ArrowRight, Building2, KeyRound, type LucideIcon } from 'lucide-react'
import type { UserRole } from '../../../shared/infrastructure/auth/sessionStorage'

interface DemoAccountConfig {
  role: UserRole
  title: string
  hint: string
  icon: LucideIcon
  email: string | undefined
  password: string | undefined
}

export interface DemoAccount {
  role: UserRole
  title: string
  hint: string
  icon: LucideIcon
  email: string
  password: string
}

export interface DemoAccessBarProps {
  disabled?: boolean
  onSelect: (account: DemoAccount) => void
}

const DEMO_ACCOUNTS: readonly DemoAccountConfig[] = [
  {
    role: 'OWNER',
    title: 'Propietario',
    hint: 'Ver cartera',
    icon: Building2,
    email: import.meta.env.VITE_DEMO_OWNER_EMAIL,
    password: import.meta.env.VITE_DEMO_OWNER_PASSWORD,
  },
  {
    role: 'TENANT',
    title: 'Inquilino',
    hint: 'Mi alquiler',
    icon: KeyRound,
    email: import.meta.env.VITE_DEMO_TENANT_EMAIL,
    password: import.meta.env.VITE_DEMO_TENANT_PASSWORD,
  },
]

function isConfiguredDemoAccount(account: DemoAccountConfig): account is DemoAccount {
  return Boolean(account.email && account.password)
}

export function DemoAccessBar({ disabled, onSelect }: DemoAccessBarProps) {
  const showDemo = import.meta.env.VITE_SHOW_DEMO_CREDENTIALS === 'true'
  const accounts = DEMO_ACCOUNTS.filter(isConfiguredDemoAccount)

  if (!showDemo || accounts.length === 0) {
    return null
  }

  return (
    <section
      aria-label="Acceso rápido de demostración"
      className="mt-4"
    >
      <div className="flex items-center gap-3">
        <span
          aria-hidden="true"
          className="h-px flex-1 bg-[var(--border)]"
        />
        <span className="text-xs font-medium text-[var(--text-tertiary)]">Probar la demo</span>
        <span
          aria-hidden="true"
          className="h-px flex-1 bg-[var(--border)]"
        />
      </div>

      <div className="mt-3 grid grid-cols-2 gap-2.5">
        {accounts.map((account) => {
          const Icon = account.icon

          return (
            <button
              className="group flex items-center justify-between gap-2 rounded-lg border border-[var(--border)] bg-[var(--surface)] px-3 py-2.5 text-left transition-[border-color,background-color] duration-[var(--duration-fast)] hover:border-[var(--brand-forest)] hover:bg-[var(--elevated)] focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[var(--brand-forest)]/25 disabled:cursor-not-allowed disabled:opacity-60"
              disabled={disabled}
              key={account.role}
              onClick={() => onSelect(account)}
              type="button"
            >
              <span className="flex min-w-0 items-center gap-2.5">
                <span className="grid size-7 shrink-0 place-items-center rounded-md bg-[var(--muted)] text-[var(--brand-forest)] transition-colors duration-[var(--duration-fast)] group-hover:bg-[var(--brand-forest)] group-hover:text-white">
                  <Icon
                    aria-hidden="true"
                    size={14}
                    strokeWidth={1.9}
                  />
                </span>
                <span className="min-w-0">
                  <span className="block truncate text-xs font-semibold text-[var(--brand-ink)]">
                    {account.title}
                  </span>
                  <span className="block truncate text-[11px] text-[var(--text-tertiary)]">
                    {account.hint}
                  </span>
                </span>
              </span>

              <ArrowRight
                aria-hidden="true"
                className="shrink-0 text-[var(--text-tertiary)] transition-[transform,color] duration-[var(--duration-fast)] group-hover:translate-x-0.5 group-hover:text-[var(--brand-forest)]"
                size={13}
                strokeWidth={2}
              />
            </button>
          )
        })}
      </div>
    </section>
  )
}
