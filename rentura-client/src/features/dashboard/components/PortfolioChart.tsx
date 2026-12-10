import type { DashboardPortfolio } from '../types'

interface PortfolioSegment {
  label: string
  count: number
  color: string
  swatch: string
}

export interface PortfolioChartProps {
  portfolio: DashboardPortfolio
  className?: string
}

export function PortfolioChart({ portfolio, className = '' }: PortfolioChartProps) {
  const { totalUnits, occupiedUnits, availableUnits, maintenanceUnits } = portfolio
  const segments: PortfolioSegment[] = [
    {
      label: 'Ocupadas',
      count: occupiedUnits,
      color: 'var(--brand-forest)',
      swatch: 'bg-[var(--brand-forest)]',
    },
    {
      label: 'Disponibles',
      count: availableUnits,
      color: 'var(--brand-green)',
      swatch: 'bg-[var(--brand-green)]',
    },
    {
      label: 'Mantenimiento',
      count: maintenanceUnits,
      color: 'var(--accent-amber)',
      swatch: 'bg-[var(--accent-amber)]',
    },
  ]
  const chartDescription = segments.map(({ label, count }) => `${label}: ${count}`).join(', ')

  return (
    <section className={`p-5 sm:p-8 ${className}`}>
      <header className="flex items-start justify-between gap-4">
        <h2 className="font-display text-2xl font-medium tracking-[-0.02em] text-[var(--brand-ink)] sm:text-3xl">
          Distribución de unidades
        </h2>
      </header>

      <div className="mt-6 grid grid-cols-[7rem_minmax(0,1fr)] items-center gap-5 sm:grid-cols-[8rem_minmax(0,1fr)] sm:gap-7">
        <DonutChart
          description={chartDescription}
          segments={segments}
          total={totalUnits}
        />
        <ul className="min-w-0 divide-y divide-[var(--border)] border-y border-[var(--border)]">
          {segments.map((segment) => {
            const percentage = totalUnits ? Math.round((segment.count / totalUnits) * 100) : 0
            return (
              <li
                className="flex items-center justify-between gap-3 py-3"
                key={segment.label}
              >
                <span className="flex min-w-0 items-center gap-2.5 text-sm text-[var(--text-secondary)]">
                  <span className={`size-2.5 shrink-0 rounded-full ${segment.swatch}`} />
                  <span className="truncate">{segment.label}</span>
                </span>
                <span className="flex shrink-0 items-baseline gap-2">
                  <strong className="font-display tabular-nums text-lg font-medium leading-none text-[var(--brand-ink)]">
                    {segment.count}
                  </strong>
                  <span className="tabular-nums text-xs text-[var(--text-tertiary)]">
                    {percentage}%
                  </span>
                </span>
              </li>
            )
          })}
        </ul>
      </div>
      {totalUnits === 0 && (
        <p className="mt-4 text-sm text-[var(--text-secondary)]">
          Añade unidades para ver su ocupación y disponibilidad.
        </p>
      )}
    </section>
  )
}

interface DonutChartProps {
  description: string
  segments: readonly PortfolioSegment[]
  total: number
}

function DonutChart({ description, segments, total }: DonutChartProps) {
  const radius = 42
  const circumference = 2 * Math.PI * radius
  const visibleSegments = segments.filter((segment) => segment.count > 0)

  return (
    <div
      aria-label={description}
      className="relative grid size-28 shrink-0 place-items-center sm:size-32"
      role="img"
    >
      <svg
        aria-hidden="true"
        className="size-full -rotate-90"
        viewBox="0 0 100 100"
      >
        <circle
          cx="50"
          cy="50"
          fill="transparent"
          r={radius}
          stroke="var(--muted)"
          strokeWidth="10"
        />
        {visibleSegments.map((segment, index) => {
          const length = (segment.count / total) * circumference
          const gap = visibleSegments.length > 1 ? 2 : 0
          const dash = Math.max(0, length - gap)
          const offset = -visibleSegments
            .slice(0, index)
            .reduce((distance, previous) => distance + (previous.count / total) * circumference, 0)

          return (
            <circle
              cx="50"
              cy="50"
              fill="transparent"
              key={segment.label}
              r={radius}
              stroke={segment.color}
              strokeDasharray={`${dash} ${circumference - dash}`}
              strokeDashoffset={offset}
              strokeLinecap={visibleSegments.length > 1 ? 'round' : 'butt'}
              strokeWidth="10"
            />
          )
        })}
      </svg>
      <div className="absolute inset-0 grid place-items-center">
        <div className="text-center">
          <strong className="font-display tabular-nums text-2xl font-medium leading-none text-[var(--brand-forest)]">
            {total}
          </strong>
          <p className="mt-1 text-xs text-[var(--text-secondary)]">
            {total === 1 ? 'unidad' : 'unidades'}
          </p>
        </div>
      </div>
    </div>
  )
}
