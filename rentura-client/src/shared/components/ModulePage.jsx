import { CircleDollarSign, Clock3 } from 'lucide-react'
import { Card, CardBody } from './ui/Card'
import { Badge } from './ui/Badge'
import { SectionHeader } from './ui/SectionHeader'

export function ModulePage({ title, description }) {
  const Icon = title === 'Pagos' ? CircleDollarSign : Clock3

  return (
    <section className="mx-auto max-w-[1440px] space-y-10 px-5 py-8 sm:px-8 lg:px-12">
      <SectionHeader
        description={description}
        title={title}
      />
      <Card>
        <CardBody>
          <span className="grid size-11 place-items-center bg-[var(--muted)] text-[var(--brand-green)]">
            <Icon
              aria-hidden="true"
              size={20}
              strokeWidth={1.8}
            />
          </span>
          <Badge
            className="mt-5"
            variant="green"
          >
            En preparación
          </Badge>
          <h3 className="mt-3  text-2xl  text-[var(--brand-ink)]">
            Estamos preparando el módulo de {title.toLocaleLowerCase('es-AR')}
          </h3>
          <p className="mt-2 max-w-xl text-sm leading-relaxed text-[var(--text-secondary)]">
            Esta sección todavía no registra ni procesa operaciones. Cuando el módulo esté listo,
            aquí verás información real de tu organización.
          </p>
        </CardBody>
      </Card>
    </section>
  )
}
