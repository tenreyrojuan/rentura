import type { CSSProperties } from 'react'

interface SkeletonBlockProps {
  className?: string
  style?: CSSProperties
}

function SkeletonBlock({ className = '', style }: SkeletonBlockProps) {
  return (
    <span
      aria-hidden="true"
      className={`block animate-pulse rounded-md bg-[var(--border)]/70 ${className}`}
      style={style}
    />
  )
}

export interface WorkspaceSkeletonProps {
  variant?: 'records' | 'dashboard'
  label?: string
}

export function WorkspaceSkeleton({
  variant = 'records',
  label = 'Cargando contenido…',
}: WorkspaceSkeletonProps) {
  const isDashboard = variant === 'dashboard'

  return (
    <section
      aria-busy="true"
      aria-label={label}
      className="mx-auto max-w-[1440px] space-y-8 px-5 py-8 sm:px-8 sm:py-10 lg:px-12"
    >
      <span
        className="sr-only"
        role="status"
      >
        {label}
      </span>

      <div aria-hidden="true">
        <div className="flex items-start justify-between gap-6">
          <div className="space-y-3">
            <SkeletonBlock className="h-8 w-52 max-w-[65vw]" />
            <SkeletonBlock className="h-4 w-72 max-w-[72vw]" />
          </div>
          <SkeletonBlock className="h-11 w-36 shrink-0" />
        </div>

        <div className="mt-8 grid gap-x-6 border-y border-[var(--border)] sm:grid-cols-2 xl:grid-cols-4">
          {Array.from({ length: isDashboard ? 4 : 3 }, (_, index) => (
            <div
              className="space-y-3 border-b border-[var(--border)] py-5 last:border-b-0 sm:border-b-0 sm:border-r sm:px-4 sm:last:border-r-0"
              key={index}
            >
              <SkeletonBlock className="h-3 w-28" />
              <SkeletonBlock className="h-8 w-24" />
              <SkeletonBlock className="h-3 w-20" />
            </div>
          ))}
        </div>

        {isDashboard ? (
          <>
            <div className="mt-8 grid gap-8 border-b border-[var(--border)] xl:grid-cols-12">
              <div className="space-y-5 py-4 xl:col-span-7">
                <SkeletonBlock className="h-7 w-56" />
                <SkeletonBlock className="h-4 w-44" />
                <div className="flex h-52 items-end gap-3 border-b border-[var(--border)] pb-3">
                  {[34, 52, 43, 76, 61, 88].map((height) => (
                    <SkeletonBlock
                      className="flex-1 rounded-t-sm"
                      key={height}
                      style={{ height: `${height}%` }}
                    />
                  ))}
                </div>
              </div>
              <div className="space-y-4 border-t border-[var(--border)] py-4 xl:col-span-5 xl:border-l xl:border-t-0 xl:pl-8">
                <SkeletonBlock className="h-7 w-48" />
                <SkeletonBlock className="mx-auto size-36 rounded-full" />
                <SkeletonBlock className="h-4 w-full" />
                <SkeletonBlock className="h-4 w-4/5" />
                <SkeletonBlock className="h-4 w-3/4" />
              </div>
            </div>
            <div className="mt-8 grid gap-8 xl:grid-cols-12">
              <div className="space-y-4 xl:col-span-7">
                <SkeletonBlock className="h-7 w-48" />
                {Array.from({ length: 3 }, (_, index) => (
                  <SkeletonBlock
                    className="h-14 w-full"
                    key={index}
                  />
                ))}
              </div>
              <div className="space-y-4 border-t border-[var(--border)] pt-6 xl:col-span-5 xl:border-l xl:border-t-0 xl:pl-8 xl:pt-0">
                <SkeletonBlock className="h-7 w-40" />
                {Array.from({ length: 3 }, (_, index) => (
                  <SkeletonBlock
                    className="h-16 w-full"
                    key={index}
                  />
                ))}
              </div>
            </div>
          </>
        ) : (
          <div className="mt-8 space-y-4">
            <SkeletonBlock className="h-11 w-full max-w-80" />
            {Array.from({ length: 3 }, (_, index) => (
              <SkeletonBlock
                className="h-24 w-full"
                key={index}
              />
            ))}
          </div>
        )}
      </div>
    </section>
  )
}
