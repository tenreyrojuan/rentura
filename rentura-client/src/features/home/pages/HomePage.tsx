import { ArrowRight, ArrowUpRight, Menu, X } from 'lucide-react'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { RolePerspective } from '../components/RolePerspective'
import propertyIllustration from '../../../assets/property-hero.svg'

interface PracticalChange {
  area: string
  problem: string
  solution: string
}

const practicalChanges: readonly PracticalChange[] = [
  {
    area: 'Contratos y ajustes',
    problem: 'Buscar en un PDF qué índice se pactó y cada cuántos meses corresponde actualizar.',
    solution:
      'Cada contrato guarda fechas, depósito, vencimiento del 1 al 28, índice (ICL, IPC o Casa Propia) y redondeo. Al activar un contrato, la unidad pasa a ocupada automáticamente.',
  },
  {
    area: 'Cobros y servicios',
    problem: 'Mezclar transferencias de alquiler con boletas de luz, agua o gas en un mismo chat.',
    solution:
      'Separás cargos de alquiler, depósito, mantenimiento y servicios (como EDET, SAT o Naturgy NOA) por período y comprobante, sin duplicar cobros en el mismo mes.',
  },
  {
    area: 'Mantenimiento',
    problem: 'Autorizar un arreglo por teléfono y perder el presupuesto que pasó el técnico.',
    solution:
      'El inquilino abre el ticket en su unidad, el propietario compara presupuestos y aprueba uno de forma explícita. Todo el recorrido queda fechado.',
  },
  {
    area: 'Control por organización',
    problem: 'Depender de una sola planilla donde cualquiera borra una fila o ve datos ajenos.',
    solution:
      'Cada organización mantiene aislados sus inmuebles, contratos y pagos. Cada persona entra con su propia cuenta y las invitaciones vencen automáticamente a los 7 días.',
  },
]

export function HomePage() {
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false)

  return (
    <div className="min-h-screen bg-(--canvas) text-(--brand-ink)">
      <header className="sticky top-0 z-30 border-b border-(--border) bg-(--canvas)/95 backdrop-blur-xs">
        <div className="mx-auto flex h-18 max-w-[1440px] items-center justify-between gap-6 px-5 sm:px-8 lg:px-12">
          <Link
            aria-label="Rentura, inicio"
            className="flex items-center gap-3"
            to="/"
          >
            <span className="grid size-9 place-items-center rounded-md bg-(--brand-forest) font-display text-lg font-semibold leading-none text-white">
              R
            </span>
            <span className="font-display text-2xl font-semibold tracking-[-0.02em] text-(--brand-ink)">
              rentura
            </span>
          </Link>

          <nav
            aria-label="Navegación principal"
            className="hidden items-center gap-8 md:flex"
          >
            <a
              className="text-sm font-medium text-(--text-secondary) transition-colors duration-(--duration-fast) hover:text-(--brand-forest)"
              href="#practica"
            >
              Qué resuelve
            </a>
            <a
              className="text-sm font-medium text-(--text-secondary) transition-colors duration-(--duration-fast) hover:text-(--brand-forest)"
              href="#roles"
            >
              Propietarios e inquilinos
            </a>
            <a
              className="text-sm font-medium text-(--text-secondary) transition-colors duration-(--duration-fast) hover:text-(--brand-forest)"
              href="#acceso"
            >
              Acceso
            </a>
          </nav>

          <div className="hidden items-center gap-4 md:flex">
            <Link
              className="inline-flex items-center gap-2 bg-(--brand-forest) px-4 py-2.5 text-sm font-semibold text-white transition-colors duration-(--duration-fast) hover:bg-(--brand-forest-deep)"
              to="/login"
            >
              Iniciar sesión
              <ArrowUpRight
                aria-hidden="true"
                size={15}
              />
            </Link>
          </div>

          <button
            aria-controls="mobile-nav"
            aria-expanded={mobileMenuOpen}
            aria-label={mobileMenuOpen ? 'Cerrar menú' : 'Abrir menú'}
            className="grid size-11 place-items-center rounded-lg border border-(--border-strong) bg-(--surface) text-(--brand-ink) transition-colors duration-(--duration-base) hover:bg-(--muted) md:hidden"
            onClick={() => setMobileMenuOpen((open) => !open)}
            type="button"
          >
            {mobileMenuOpen ? (
              <X
                aria-hidden="true"
                size={18}
              />
            ) : (
              <Menu
                aria-hidden="true"
                size={18}
              />
            )}
          </button>
        </div>

        <nav
          aria-hidden={!mobileMenuOpen}
          aria-label="Navegación móvil"
          className={`overflow-hidden bg-(--surface) transition-[max-height,opacity] duration-(--duration-base) ease-(--ease-out) md:hidden ${
            mobileMenuOpen
              ? 'max-h-80 border-t border-(--border) px-5 py-4 opacity-100'
              : 'max-h-0 border-t border-transparent px-5 py-0 opacity-0'
          }`}
          id="mobile-nav"
          inert={!mobileMenuOpen}
        >
          <div className="flex flex-col gap-3">
            <a
              className="py-2 text-sm font-medium text-(--brand-ink)"
              href="#practica"
              onClick={() => setMobileMenuOpen(false)}
            >
              Qué resuelve
            </a>
            <a
              className="py-2 text-sm font-medium text-(--brand-ink)"
              href="#roles"
              onClick={() => setMobileMenuOpen(false)}
            >
              Propietarios e inquilinos
            </a>
            <a
              className="py-2 text-sm font-medium text-(--brand-ink)"
              href="#acceso"
              onClick={() => setMobileMenuOpen(false)}
            >
              Acceso
            </a>
            <Link
              className="mt-2 inline-flex items-center justify-center gap-2 bg-(--brand-forest) px-4 py-3 text-sm font-semibold text-white"
              onClick={() => setMobileMenuOpen(false)}
              to="/login"
            >
              Iniciar sesión
              <ArrowUpRight
                aria-hidden="true"
                size={15}
              />
            </Link>
          </div>
        </nav>
      </header>

      <main>
        <section className="mx-auto max-w-[1440px] px-5 py-5 sm:px-8 lg:px-12 lg:py-7">
          <div className="grid w-full overflow-hidden rounded-2xl border border-(--border) bg-(--surface) lg:min-h-[min(42rem,calc(100svh-8.5rem))] lg:grid-cols-12">
            <div className="flex flex-col justify-between p-6 sm:p-8 lg:col-span-6 lg:border-r lg:border-(--border) lg:p-10 xl:p-12">
              <div>
                <h1 className="font-display max-w-[13ch] text-[clamp(2.5rem,4.6vw,4rem)] font-medium leading-[1.02] tracking-[-0.03em] text-(--brand-ink)">
                  Alquileres al día, sin planillas ni chats perdidos.
                </h1>

                <p className="mt-5 max-w-[44ch] text-base leading-7 text-(--text-secondary)">
                  Llevá edificios, contratos con ajuste ICL o IPC, cobros en pesos y arreglos en un
                  solo registro compartido entre propietario e inquilino.
                </p>

                <div className="mt-7 flex flex-wrap items-center gap-3">
                  <Link
                    className="inline-flex items-center gap-2 rounded-md bg-(--brand-forest) px-5 py-3 text-sm font-bold text-white transition-[background-color,transform] duration-(--duration-base) hover:bg-(--brand-forest-deep) active:translate-y-px"
                    to="/login"
                  >
                    Ingresar al sistema
                    <ArrowRight
                      aria-hidden="true"
                      size={16}
                    />
                  </Link>
                  <a
                    className="inline-flex items-center gap-1.5 rounded-md px-2 py-2 text-sm font-semibold text-(--brand-forest) transition-colors duration-(--duration-base) hover:bg-(--muted)"
                    href="#practica"
                  >
                    Ver qué resuelve
                  </a>
                </div>
              </div>

              <dl className="mt-8 grid grid-cols-2 gap-5 border-t border-(--border) pt-5">
                <div>
                  <dt className="text-xs font-medium text-(--text-tertiary)">Acceso seguro</dt>
                  <dd className="mt-1 text-sm font-semibold text-(--brand-ink)">
                    Invitación directa por rol
                  </dd>
                </div>
              </dl>
            </div>

            <div className="surface-dark relative hidden bg-(--brand-forest-deep) p-3 sm:block lg:col-span-6 lg:p-4">
              <figure className="h-full min-h-64 overflow-hidden rounded-xl bg-(--muted) sm:min-h-72 lg:min-h-0">
                <img
                  alt="Ilustración de una vivienda rodeada de vegetación"
                  className="h-full max-h-[38rem] w-full object-cover object-center lg:max-h-none"
                  height="620"
                  src={propertyIllustration}
                  width="760"
                />
              </figure>
            </div>
          </div>
        </section>

        <section
          className="mx-auto max-w-[1440px] scroll-mt-20 px-5 py-16 sm:px-8 lg:px-12 lg:py-24"
          id="practica"
        >
          <div className="grid gap-10 lg:grid-cols-12">
            <div className="lg:col-span-4">
              <h2 className="font-display max-w-sm text-3xl font-medium leading-[1.08] tracking-[-0.025em] text-(--brand-ink) sm:text-[2.6rem]">
                Pensado para el día a día de administrar propiedades.
              </h2>
              <p className="mt-4 max-w-sm text-[15px] leading-7 text-(--text-secondary)">
                Sin funciones de adorno: cada pantalla responde a una tarea concreta del mes, desde
                cargar un contrato hasta aprobar un arreglo.
              </p>
            </div>

            <div className="divide-y divide-(--border) border-y border-(--border) lg:col-span-8">
              {practicalChanges.map((item) => (
                <article
                  className="grid gap-4 py-7 sm:grid-cols-12 sm:gap-6"
                  key={item.area}
                >
                  <h3 className="font-display text-xl font-medium leading-snug text-(--brand-forest) sm:col-span-4">
                    {item.area}
                  </h3>
                  <div className="space-y-2 sm:col-span-8">
                    <p className="text-sm font-medium text-(--text-secondary) line-through decoration-2 decoration-(--brand-forest)">
                      {item.problem}
                    </p>
                    <p className="max-w-[60ch] text-[15px] leading-7 text-(--brand-ink)">
                      {item.solution}
                    </p>
                  </div>
                </article>
              ))}
            </div>
          </div>
        </section>

        <RolePerspective />

        <section
          className="surface-dark bg-(--brand-forest-deep) text-white"
          id="acceso"
        >
          <div className="mx-auto flex max-w-[1440px] flex-col items-start justify-between gap-8 px-5 py-16 sm:px-8 lg:flex-row lg:items-end lg:px-12 lg:py-20">
            <div className="max-w-xl">
              <h2 className="font-display text-3xl font-medium leading-[1.08] tracking-[-0.025em] text-white sm:text-4xl">
                ¿Ya tenés cuenta o recibiste una invitación?
              </h2>
              <p className="mt-4 text-sm leading-7 text-(--text-on-brand-secondary)">
                Ingresá como propietario para gestionar tu organización o como inquilino para
                consultar tu contrato, tus pagos y tus tickets de mantenimiento.
              </p>
            </div>

            <Link
              className="inline-flex shrink-0 items-center gap-2 rounded-md bg-(--brand-forest) px-6 py-3.5 text-sm font-bold text-white transition-colors duration-(--duration-base) hover:bg-(--brand-green)"
              to="/login"
            >
              Ir al inicio de sesión
              <ArrowRight
                aria-hidden="true"
                size={16}
              />
            </Link>
          </div>
        </section>
      </main>

      <footer className="border-t border-(--border) bg-(--canvas)">
        <div className="mx-auto flex max-w-[1440px] flex-col justify-between gap-6 px-5 py-8 sm:flex-row sm:items-center sm:px-8 lg:px-12">
          <div className="flex items-center gap-3">
            <span className="font-display text-xl font-semibold text-(--brand-forest)">
              rentura
            </span>
            <span className="text-xs text-(--text-tertiary)">
              Administración de alquileres
            </span>
          </div>
          <div className="flex flex-wrap items-center gap-6 text-xs text-(--text-secondary)">
            <a
              className="hover:text-(--brand-forest) hover:underline"
              href="#practica"
            >
              Qué resuelve
            </a>
            <a
              className="hover:text-(--brand-forest) hover:underline"
              href="#roles"
            >
              Roles
            </a>
            <Link
              className="font-semibold text-(--brand-forest) hover:underline"
              to="/login"
            >
              Iniciar sesión
            </Link>
          </div>
        </div>
      </footer>
    </div>
  )
}
