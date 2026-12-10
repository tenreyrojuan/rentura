import { useState } from 'react'
import { ArrowRight, Check, KeyRound, UserCheck } from 'lucide-react'
import { Link } from 'react-router-dom'

type PerspectiveRole = 'owner' | 'tenant'

interface RoleDetail {
  title: string
  summary: string
  items: readonly string[]
}

const roleDetails: Record<PerspectiveRole, RoleDetail> = {
  owner: {
    title: 'Lo que controla el propietario',
    summary:
      'Administrás tu cartera completa desde una misma cuenta, con visibilidad sobre cada unidad, contrato y peso cobrado.',
    items: [
      'Alta de edificios, casas y unidades con estado real (ocupada, disponible o en mantenimiento).',
      'Contratos con fechas, depósito, día de vencimiento, índice de ajuste (ICL, IPC o Casa Propia) y regla de redondeo.',
      'Registro de cobros mensuales, cargas de servicios como EDET, SAT o Naturgy NOA y seguimiento de vencidos.',
      'Invitación individual por correo con enlace de un solo uso para cada inquilino, revocable en cualquier momento.',
      'Carga de presupuestos de proveedores y aprobación explícita antes de ejecutar un arreglo.',
    ],
  },
  tenant: {
    title: 'Lo que ve el inquilino',
    summary:
      'Accede con su propio usuario solo a su contrato y su unidad, sin depender de mensajes sueltos para pedir un dato.',
    items: [
      'Condiciones vigentes de su alquiler: fechas, importe mensual, depósito y día de vencimiento.',
      'Historial de pagos acreditados y cargos pendientes con fecha de vencimiento clara.',
      'Apertura de tickets de mantenimiento vinculados directamente a su unidad con contrato activo.',
      'Seguimiento del estado de cada arreglo desde que se abre hasta que se resuelve.',
    ],
  },
}

export function RolePerspective() {
  const [role, setRole] = useState<PerspectiveRole>('owner')
  const active = roleDetails[role]

  return (
    <section
      className="border-t border-[var(--border)] bg-[var(--surface)]"
      id="roles"
    >
      <div className="mx-auto grid max-w-[1440px] gap-12 px-5 py-20 sm:px-8 lg:grid-cols-12 lg:px-12 lg:py-28">
        <div className="lg:col-span-5">
          <h2 className="font-display max-w-md text-3xl font-medium leading-[1.08] tracking-[-0.025em] text-[var(--brand-ink)] sm:text-[2.6rem]">
            Un mismo historial, permisos separados desde el primer día.
          </h2>
          <p className="mt-5 max-w-md text-[15px] leading-7 text-[var(--text-secondary)]">
            Cada persona entra con su propio correo y ve únicamente lo que le corresponde dentro de
            la organización. No hay contraseñas compartidas ni planillas duplicadas.
          </p>

          <div
            aria-label="Seleccionar perspectiva de rol"
            className="mt-8 inline-flex rounded-lg border border-[var(--border-strong)] bg-[var(--canvas)] p-1"
            role="tablist"
          >
            <button
              aria-selected={role === 'owner'}
              className={`inline-flex items-center gap-2 rounded-md px-4 py-2.5 text-sm font-semibold transition-colors duration-[var(--duration-base)] ${
                role === 'owner'
                  ? 'bg-[var(--brand-forest)] text-white'
                  : 'text-[var(--text-secondary)] hover:text-[var(--brand-ink)]'
              }`}
              onClick={() => setRole('owner')}
              role="tab"
              type="button"
            >
              <KeyRound
                aria-hidden="true"
                size={15}
              />
              Propietario
            </button>
            <button
              aria-selected={role === 'tenant'}
              className={`inline-flex items-center gap-2 rounded-md px-4 py-2.5 text-sm font-semibold transition-colors duration-[var(--duration-base)] ${
                role === 'tenant'
                  ? 'bg-[var(--brand-forest)] text-white'
                  : 'text-[var(--text-secondary)] hover:text-[var(--brand-ink)]'
              }`}
              onClick={() => setRole('tenant')}
              role="tab"
              type="button"
            >
              <UserCheck
                aria-hidden="true"
                size={15}
              />
              Inquilino
            </button>
          </div>
        </div>

        <div
          className="rounded-2xl border border-[var(--border)] bg-[var(--canvas)] p-6 sm:p-9 lg:col-span-7"
          key={role}
          role="tabpanel"
        >
          <h3 className="font-display text-2xl font-medium tracking-[-0.02em] text-[var(--brand-forest)]">
            {active.title}
          </h3>
          <p className="mt-2.5 max-w-xl text-sm leading-6 text-[var(--text-secondary)]">
            {active.summary}
          </p>

          <ul className="mt-7 divide-y divide-[var(--border)] border-y border-[var(--border)]">
            {active.items.map((item) => (
              <li
                className="flex items-start gap-3.5 py-3.5 text-sm leading-6 text-[var(--brand-ink)]"
                key={item}
              >
                <span className="mt-1 grid size-5 shrink-0 place-items-center rounded-full bg-[var(--brand-forest)] text-white">
                  <Check
                    aria-hidden="true"
                    size={12}
                    strokeWidth={2.5}
                  />
                </span>
                <span>{item}</span>
              </li>
            ))}
          </ul>

          <div className="mt-7 flex flex-wrap items-center justify-between gap-4">
            <p className="text-xs leading-5 text-[var(--text-tertiary)]">
              El alta de inquilinos funciona por invitación directa y vence a los 7 días.
            </p>
            <Link
              className="inline-flex items-center gap-2 bg-[var(--brand-forest)] px-5 py-3 text-sm font-semibold text-white transition-colors duration-[var(--duration-fast)] hover:bg-[var(--brand-forest-deep)]"
              to="/login"
            >
              Entrar a mi cuenta
              <ArrowRight
                aria-hidden="true"
                size={15}
              />
            </Link>
          </div>
        </div>
      </div>
    </section>
  )
}
