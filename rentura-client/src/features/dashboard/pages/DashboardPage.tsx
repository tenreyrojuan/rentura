import { CirclePlus } from 'lucide-react'
import { Link } from 'react-router-dom'
import { useAppContext } from '../../../app/context/useAppContext'
import Header from '../../../shared/components/Header'
import { WorkspaceSkeleton } from '../../../shared/components/ui/WorkspaceSkeleton'
import { PortfolioChart } from '../components/PortfolioChart'
import { PropertyList } from '../components/PropertyList'
import { RecentActivity } from '../components/RecentActivity'
import { StatCard } from '../components/StatCard'
import { useDashboard } from '../hooks/useDashboard'
import type { DashboardIncomePoint } from '../types'

export function DashboardPage() {
  const { dashboard, loading, error } = useDashboard()
  const { user, locale } = useAppContext()
  const firstName = user?.name?.trim().split(/\s+/)[0] ?? ''

  if (loading) {
    return (
      <WorkspaceSkeleton
        label="Cargando el resumen…"
        variant="dashboard"
      />
    )
  }

  return (
    <section className="mx-auto max-w-[1440px] px-5 py-8 sm:px-8 sm:py-10 lg:px-12">
      <Header
        title={`Buen día, ${firstName}`}
        subtitle={
          'Este es el estado de tu administración. Los importes corresponden a cobros registrados, no a proyecciones.'
        }
      ></Header>

      {error && (
        <div
          className="mt-6 border border-[var(--accent-amber)]/35 bg-[var(--accent-amber-soft)] px-4 py-3 text-sm text-[var(--accent-amber)]"
          role="status"
        >
          {error} Mostrando el último resumen disponible.
        </div>
      )}

      <section
        aria-label="Indicadores"
        className="mt-2 grid border-b border-[var(--border)] sm:grid-cols-2 xl:grid-cols-4"
      >
        {dashboard.stats.map((stat) => (
          <StatCard
            key={stat.label}
            {...stat}
          />
        ))}
      </section>

      <section className="grid border-b border-[var(--border)] xl:grid-cols-12">
        <IncomeChart
          data={dashboard.incomeHistory}
          loading={loading}
          locale={locale}
          total={dashboard.stats.find((stat) => stat.label === 'Ingresos del mes')?.value ?? '—'}
        />
        <PortfolioChart
          className="border-t border-[var(--border)] xl:col-span-5 xl:border-l xl:border-t-0"
          portfolio={dashboard.portfolio}
        />
      </section>

      {dashboard.properties.length ? (
        <section className="grid xl:grid-cols-12">
          <PropertyList
            className="xl:col-span-7"
            properties={dashboard.properties}
          />
          <RecentActivity
            activities={dashboard.recentActivity}
            className="border-t border-[var(--border)] xl:col-span-5 xl:border-l xl:border-t-0"
          />
        </section>
      ) : (
        <PortfolioSetup />
      )}
    </section>
  )
}

function PortfolioSetup() {
  return (
    <section className="grid gap-6 border-t border-[var(--border)] py-8 sm:py-10 lg:grid-cols-[minmax(0,1fr)_auto] lg:items-end">
      <div className="max-w-2xl">
        <h2 className="font-display text-2xl font-medium tracking-[-0.02em] text-[var(--brand-ink)] sm:text-3xl">
          Agrega tu primera propiedad
        </h2>
        <p className="mt-2 max-w-xl text-sm leading-6 text-[var(--text-secondary)]">
          Añade el inmueble y sus unidades para empezar a vincular contratos, registrar cobros y
          recibir solicitudes.
        </p>
      </div>
      <Link
        className="inline-flex min-h-11 w-fit items-center gap-2 rounded-lg bg-[var(--brand-forest)] px-4 py-3 text-sm font-semibold text-white transition-colors duration-[var(--duration-base)] hover:bg-[var(--brand-forest-deep)]"
        state={{ openCreate: true }}
        to="/propiedades"
      >
        <CirclePlus
          aria-hidden="true"
          size={17}
          strokeWidth={1.8}
        />
        Crear propiedad
      </Link>
    </section>
  )
}

interface IncomeChartProps {
  data: readonly DashboardIncomePoint[]
  loading: boolean
  locale: string
  total: string
}

function IncomeChart({ data, loading, locale, total }: IncomeChartProps) {
  const maxAmount = data.length ? Math.max(1, ...data.map((item) => item.amount)) : 1
  const hasPayments = data.some((item) => item.amount > 0)

  return (
    <section className="p-5 sm:p-8 xl:col-span-7">
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h2 className="font-display text-2xl font-medium tracking-[-0.02em] text-[var(--brand-ink)] sm:text-3xl">
            Ingresos registrados
          </h2>
          <p className="mt-1 text-sm text-[var(--text-secondary)]">
            Cobros de los últimos seis meses
          </p>
        </div>
        <div className="text-right">
          <p className="text-xs text-[var(--text-tertiary)]">Este mes</p>
          <strong className="font-display tabular-nums mt-1 block text-2xl font-medium leading-none text-[var(--brand-forest)]">
            {total}
          </strong>
        </div>
      </div>

      {hasPayments ? (
        <div className="mt-8">
          <ul className="sr-only">
            {data.map(({ month, amount }) => (
              <li key={month}>
                {formatMonth(month, locale)}: {amount}
              </li>
            ))}
          </ul>
          <div
            aria-hidden="true"
            className={`flex h-56 items-end gap-2 border-b border-[var(--border)] pb-3 sm:gap-4 ${loading ? 'animate-pulse opacity-60' : ''}`}
          >
            {data.map(({ month, amount }) => (
              <div
                className="group flex h-full flex-1 flex-col items-center justify-end gap-2"
                key={month}
              >
                <div
                  className="w-full max-w-10 bg-[var(--brand-forest)] transition-colors duration-[var(--duration-base)] group-hover:bg-[var(--brand-green)]"
                  style={{
                    height: `${(amount / maxAmount) * 100}%`,
                    minHeight: amount ? '3px' : '0',
                  }}
                  title={`${formatMonth(month, locale)}: ${amount}`}
                />
                <span className=" text-xs   text-[var(--text-tertiary)]">
                  {formatMonth(month, locale)}
                </span>
              </div>
            ))}
          </div>
        </div>
      ) : (
        <div className="mt-8 border-b border-[var(--border)] py-8">
          <p className="text-sm text-[var(--text-secondary)]">
            Todavía no hay cobros registrados para mostrar.
          </p>
          <Link
            className="mt-3 inline-flex min-h-11 items-center text-xs font-semibold   text-[var(--brand-forest)] underline decoration-[var(--border-strong)] underline-offset-4 hover:decoration-[var(--brand-forest)]"
            to="/pagos"
          >
            Registrar un cargo
          </Link>
        </div>
      )}

      <p className="mt-4 text-sm text-[var(--text-secondary)]">
        Importes efectivamente recibidos según la moneda de cada contrato.
      </p>
    </section>
  )
}

function formatMonth(value: string, locale: string): string {
  if (!/^\d{4}-\d{2}$/.test(value)) return value
  return new Intl.DateTimeFormat(locale, { month: 'short' }).format(
    new Date(`${value}-01T12:00:00Z`),
  )
}
