import { EmptyState } from '../../../shared/components/EmptyState'
import type { DashboardActivityItem } from '../types'

export interface RecentActivityProps {
  activities: readonly DashboardActivityItem[]
  className?: string
}

export function RecentActivity({ activities, className = '' }: RecentActivityProps) {
  return (
    <section className={`p-5 sm:p-8 ${className}`}>
      <div>
        <h2 className="text-3xl text-(--brand-ink)">Actividad</h2>
      </div>

      {activities.length ? (
        <ol className="mt-7">
          {activities.map((activity) => (
            <li
              className="grid grid-cols-[0.7rem_1fr] gap-3 border-t border-(--border) py-4 last:border-b"
              key={`${activity.title}-${activity.date}`}
            >
              <span className="mt-1.5 size-1.5 rounded-full bg-(--brand-green) ring-1 ring-(--brand-forest)/30" />
              <div className="min-w-0">
                <div className="flex flex-wrap items-baseline justify-between gap-2">
                  <p className="text-sm font-semibold text-(--brand-ink)">{activity.title}</p>
                  <span className={` text-xs   ${activity.tone ?? ''}`}>{activity.value}</span>
                </div>
                <p className="mt-0.5 truncate text-xs text-(--text-secondary)">
                  {activity.description}
                </p>
                <p className="mt-1  text-xs   text-(--text-tertiary)">{activity.date}</p>
              </div>
            </li>
          ))}
        </ol>
      ) : (
        <EmptyState
          className="mt-6"
          description="Los movimientos de tu cuenta se mostrarán aquí."
          title="Sin actividad reciente"
        />
      )}
    </section>
  )
}
