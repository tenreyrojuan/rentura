import { ChevronLeft, ChevronRight, LogOut } from 'lucide-react'
import { type SyntheticEvent, useRef, useState } from 'react'
import { Link, NavLink, Outlet, useLocation } from 'react-router-dom'
import { useAppContext } from '../context/useAppContext'
import { workspaceRoutes } from '../routes/routeConfig'

interface NavPreview {
  label: string
  top: number
}

export function WorkspaceLayout() {
  const { user, logout } = useAppContext()
  const [collapsed, setCollapsed] = useState(true)
  const [navPreview, setNavPreview] = useState<NavPreview | null>(null)
  const navPreviewTimer = useRef<number | null>(null)
  const location = useLocation()

  if (!user) {
    return null
  }

  const activeRoute = workspaceRoutes.find((route) =>
    location.pathname.startsWith(`/${route.path}`),
  )
  const visibleRoutes = workspaceRoutes.filter((route) => route.roles.includes(user.role))
  const homePath = user.role === 'TENANT' ? '/contratos' : '/resumen'

  function showNavPreview(label: string, event: SyntheticEvent<HTMLElement>) {
    if (!collapsed) return
    if (navPreviewTimer.current !== null) window.clearTimeout(navPreviewTimer.current)
    const bounds = event.currentTarget.getBoundingClientRect()
    setNavPreview({ label, top: bounds.top + bounds.height / 2 })
  }

  function hideNavPreview() {
    if (navPreviewTimer.current !== null) window.clearTimeout(navPreviewTimer.current)
    navPreviewTimer.current = window.setTimeout(() => setNavPreview(null), 140)
  }

  return (
    <div className="min-h-screen bg-[var(--canvas)] text-[var(--brand-ink)]">
      <aside
        className={`surface-dark fixed inset-y-0 left-0 z-20 hidden flex-col border-r border-white/10 bg-[var(--brand-forest-deep)] py-5 transition-[width,padding] duration-[var(--duration-slow)] ease-[var(--ease-out)] lg:flex ${
          collapsed ? 'w-16 px-2' : 'w-[272px] px-5'
        }`}
      >
        <div
          className={`flex ${
            collapsed ? 'flex-col items-center gap-3' : 'items-center justify-between gap-3'
          }`}
        >
          <Brand
            collapsed={collapsed}
            homePath={homePath}
          />
          <button
            aria-controls="workspace-nav"
            aria-expanded={!collapsed}
            aria-label={collapsed ? 'Expandir navegación' : 'Contraer navegación'}
            className="grid size-9 shrink-0 place-items-center rounded-lg text-[var(--text-on-brand-secondary)] transition-[background-color,color] duration-[var(--duration-base)] hover:bg-white/10 hover:text-white focus-visible:ring-2 focus-visible:ring-[var(--brand-green-light)]"
            onClick={() => {
              setNavPreview(null)
              setCollapsed((value) => !value)
            }}
            title={collapsed ? 'Expandir navegación' : 'Contraer navegación'}
            type="button"
          >
            {collapsed ? (
              <ChevronRight
                aria-hidden="true"
                size={18}
              />
            ) : (
              <ChevronLeft
                aria-hidden="true"
                size={18}
              />
            )}
          </button>
        </div>

        <div
          className={`mt-8 border-b border-white/15 pb-3 ${collapsed ? 'text-center' : 'text-right'}`}
        >
          <span className={collapsed ? 'sr-only' : 'text-xs text-[var(--text-on-brand-secondary)]'}>
            {user.role === 'OWNER' ? 'Propietario' : 'Inquilino'}
          </span>
        </div>

        <nav
          aria-label="Navegación principal"
          className="mt-3 min-h-0 flex-1 space-y-1 overflow-x-hidden overflow-y-auto"
          id="workspace-nav"
        >
          {visibleRoutes.map((route) => (
            <NavLink
              aria-label={route.label}
              className={({ isActive }) =>
                `group relative flex min-h-11 items-center rounded-lg border text-sm transition-[background-color,border-color,color] duration-[var(--duration-base)] ease-[var(--ease-out)] ${
                  collapsed ? 'justify-center px-0' : 'gap-3 px-3'
                } ${
                  isActive
                    ? 'border-white/25 bg-white/5 text-white'
                    : 'border-transparent text-[var(--text-on-brand-secondary)] hover:bg-white/5 hover:text-white'
                }`
              }
              key={route.path}
              onBlur={() => setNavPreview(null)}
              onClick={() => setNavPreview(null)}
              onFocus={(event) => showNavPreview(route.label, event)}
              onMouseEnter={(event) => showNavPreview(route.label, event)}
              onMouseLeave={hideNavPreview}
              to={`/${route.path}`}
            >
              {({ isActive }) => (
                <>
                  <route.icon
                    aria-hidden="true"
                    size={16}
                    strokeWidth={1.8}
                  />
                  <span className={collapsed ? 'sr-only' : isActive ? 'font-semibold' : ''}>
                    {route.label}
                  </span>
                </>
              )}
            </NavLink>
          ))}
        </nav>

        <footer
          className={`mt-auto shrink-0 border-t border-white/15 pt-4 ${
            collapsed ? 'flex flex-col items-center gap-2' : ''
          }`}
        >
          <div className={`mb-4 flex items-center gap-3 ${collapsed ? 'flex-col px-0' : 'px-2'}`}>
            <span
              aria-hidden="true"
              className="grid size-8 shrink-0 place-items-center rounded-full border border-white/25 bg-white/5 text-sm font-semibold text-white"
            >
              {user.name.slice(0, 1).toUpperCase()}
            </span>
            <span className={collapsed ? 'sr-only' : 'min-w-0'}>
              <span className="block truncate text-sm font-semibold text-white">{user.name}</span>
              <span className="block truncate text-xs text-[var(--text-on-brand-secondary)]">
                {user.organizationName || 'Mi organización'}
              </span>
            </span>
          </div>
          <button
            aria-label="Cerrar sesión"
            className={`group relative flex min-h-11 items-center rounded-lg text-xs font-semibold text-[var(--text-on-brand-secondary)] transition-[background-color,color] duration-[var(--duration-base)] hover:bg-white/5 hover:text-white ${
              collapsed ? 'w-11 justify-center' : 'w-full gap-3 border-t border-white/10 px-3'
            }`}
            onBlur={() => setNavPreview(null)}
            onClick={() => {
              void logout()
            }}
            onFocus={(event) => showNavPreview('Cerrar sesión', event)}
            onMouseEnter={(event) => showNavPreview('Cerrar sesión', event)}
            onMouseLeave={hideNavPreview}
            type="button"
          >
            <LogOut
              aria-hidden="true"
              size={16}
              strokeWidth={1.8}
            />
            <span className={collapsed ? 'sr-only' : ''}>Cerrar sesión</span>
          </button>
        </footer>
        {collapsed && navPreview && (
          <span
            aria-hidden="true"
            className="pointer-events-none fixed left-[4.75rem] z-[60] -translate-y-1/2 whitespace-nowrap rounded-xl border border-[var(--border)] bg-[var(--surface)] px-3 py-2 text-sm font-medium text-[var(--brand-ink)] shadow-[0_8px_24px_rgba(16,35,27,0.12)]"
            style={{ top: navPreview.top }}
          >
            {navPreview.label}
          </span>
        )}
      </aside>

      <div
        className={`min-w-0 transition-[padding] duration-[var(--duration-slow)] ease-[var(--ease-out)] ${
          collapsed ? 'lg:pl-16' : 'lg:pl-[272px]'
        }`}
      >
        <a
          className="sr-only focus:not-sr-only focus:absolute focus:left-4 focus:top-3 focus:z-30 focus:bg-[var(--brand-forest)] focus:px-3 focus:py-2 focus:text-xs focus:font-semibold focus:text-white"
          href="#contenido"
        >
          Saltar al contenido
        </a>
        <header className="flex h-14 items-center justify-between gap-4 border-b border-[var(--border)] bg-[var(--canvas)] px-5 sm:px-8">
          <div className="flex min-w-0 items-center gap-3">
            <Link
              aria-label="Rentura, inicio"
              className="grid size-11 shrink-0 place-items-center rounded-md bg-[var(--brand-forest)] text-sm text-white lg:hidden"
              to={homePath}
            >
              R
            </Link>
            <p className="flex min-w-0 items-center gap-2 text-xs text-[var(--text-tertiary)]">
              <span className="hidden text-[var(--text-secondary)] sm:inline">
                {user.organizationName || 'Rentura'}
              </span>
              <span className="hidden sm:inline">/</span>
              <span className="truncate text-[var(--brand-forest)]">
                {activeRoute?.label ?? 'Espacio de trabajo'}
              </span>
            </p>
          </div>
          <div className="flex shrink-0 items-center">
            <button
              className="inline-flex min-h-11 items-center gap-2 text-xs font-semibold text-[var(--brand-forest)] lg:hidden"
              onClick={() => {
                void logout()
              }}
              type="button"
            >
              <LogOut
                aria-hidden="true"
                size={14}
                strokeWidth={1.7}
              />
              Salir
            </button>
          </div>
        </header>

        <nav
          aria-label="Navegación móvil"
          className="flex gap-1 overflow-x-auto border-b border-[var(--border)] bg-[var(--canvas)] px-4 py-2 lg:hidden"
        >
          {visibleRoutes.map((route) => (
            <NavLink
              className={({ isActive }) =>
                `flex min-h-11 items-center gap-2 whitespace-nowrap border-b-2 px-3 text-xs font-semibold transition-colors duration-[var(--duration-fast)] ${
                  isActive
                    ? 'border-[var(--brand-forest)] text-[var(--brand-forest)]'
                    : 'border-transparent text-[var(--text-secondary)] hover:text-[var(--brand-forest)]'
                }`
              }
              key={route.path}
              to={`/${route.path}`}
            >
              {route.label}
            </NavLink>
          ))}
        </nav>

        <section
          aria-label={activeRoute?.label ?? 'Contenido'}
          className="min-h-[calc(100vh-3.5rem)] scroll-mt-16"
          id="contenido"
        >
          <Outlet />
        </section>
      </div>
    </div>
  )
}

function Brand({ homePath, collapsed }: { homePath: string; collapsed: boolean }) {
  return (
    <Link
      aria-label="Rentura, inicio"
      className={`flex items-center ${collapsed ? '' : 'gap-3 px-2'}`}
      to={homePath}
    >
      <span className="grid size-8 shrink-0 place-items-center rounded-md bg-[var(--surface)] font-display text-sm font-semibold leading-none text-[var(--brand-forest)]">
        R
      </span>
      <span
        className={
          collapsed
            ? 'sr-only'
            : 'font-display text-[1.65rem] font-semibold leading-none tracking-[-0.02em] text-white'
        }
      >
        rentura
      </span>
    </Link>
  )
}
