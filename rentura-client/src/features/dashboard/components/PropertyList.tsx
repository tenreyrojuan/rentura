import { useMemo, useState } from 'react'
import { EmptyState } from '../../../shared/components/EmptyState'
import { PropertySummaryRow } from '../../../shared/components/PropertySummaryRow'
import { SearchField } from '../../../shared/components/ui/SearchField'
import type { DashboardPropertySummary } from '../types'

export interface PropertyListProps {
  properties: readonly DashboardPropertySummary[]
  className?: string
}

export function PropertyList({ properties, className = '' }: PropertyListProps) {
  const [query, setQuery] = useState('')
  const filteredProperties = useMemo(() => {
    const normalizedQuery = query.trim().toLocaleLowerCase('es-AR')
    return properties.filter((property) =>
      `${property.name} ${property.address}`.toLocaleLowerCase('es-AR').includes(normalizedQuery),
    )
  }, [properties, query])

  return (
    <section className={`p-5 sm:p-8 ${className}`}>
      <header className="flex flex-wrap items-end justify-between gap-3">
        <div>
          <h2 className="font-display text-2xl font-medium tracking-[-0.02em] text-[var(--brand-ink)] sm:text-3xl">
            Propiedades
          </h2>
          <p className="mt-1 text-sm text-[var(--text-secondary)]">
            {query ? `${filteredProperties.length} de ${properties.length}` : properties.length}{' '}
            {properties.length === 1 ? 'inmueble' : 'inmuebles'}
          </p>
        </div>
        <SearchField
          className="w-full sm:max-w-64"
          id="dashboard-property-search"
          label="Buscar propiedades"
          onChange={(event) => setQuery(event.target.value)}
          placeholder="Nombre o dirección"
          value={query}
        />
      </header>

      {filteredProperties.length ? (
        <ul className="mt-5 divide-y divide-[var(--border)] border-y border-[var(--border)]">
          {filteredProperties.map((property) => (
            <li key={property.id}>
              <PropertySummaryRow
                address={property.address}
                metrics={[
                  { label: 'Unidades', value: property.units },
                  { label: 'Ocupación', value: `${property.occupancy}%` },
                  { label: 'Este mes', value: property.revenue ?? '—' },
                ]}
                name={property.name}
              />
            </li>
          ))}
        </ul>
      ) : (
        <EmptyState
          className="mt-5"
          description={
            properties.length
              ? 'Prueba con otro nombre o dirección.'
              : 'Los inmuebles de tu organización aparecerán aquí.'
          }
          title={properties.length ? 'Sin coincidencias' : 'Sin propiedades cargadas'}
        />
      )}
    </section>
  )
}
