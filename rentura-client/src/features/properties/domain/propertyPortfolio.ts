import type { PropertyListItem } from '../types'

export interface PropertiesSummaryStat {
  label: string
  value: number
}

export interface PropertiesSummary {
  activeCount: number
  unitCount: number
  occupiedCount: number
  statItems: readonly PropertiesSummaryStat[]
}

export function buildPropertiesSummary(properties: readonly PropertyListItem[]): PropertiesSummary {
  const activeCount = properties.filter((property) => property.status === 'ACTIVE').length
  const unitCount = properties.reduce((total, property) => total + property.units, 0)
  const occupiedCount = properties.reduce((total, property) => total + property.occupied, 0)

  return {
    activeCount,
    unitCount,
    occupiedCount,
    statItems: [
      { label: 'Propiedades activas', value: activeCount },
      { label: 'Unidades visibles', value: unitCount },
      { label: 'Unidades ocupadas', value: occupiedCount },
    ],
  }
}

export function filterProperties(
  properties: readonly PropertyListItem[],
  searchQuery: string,
): PropertyListItem[] {
  const normalizedSearch = searchQuery.trim().toLocaleLowerCase('es-AR')
  if (!normalizedSearch) {
    return [...properties]
  }

  return properties.filter((property) =>
    `${property.name} ${property.address} ${property.city}`
      .toLocaleLowerCase('es-AR')
      .includes(normalizedSearch),
  )
}

export function calculatePropertyOccupancy(
  property: Pick<PropertyListItem, 'units' | 'occupied'>,
): number {
  return property.units ? Math.round((property.occupied / property.units) * 100) : 0
}

export function shouldOpenCreateFromState(state: unknown): boolean {
  return (
    typeof state === 'object' &&
    state !== null &&
    'openCreate' in state &&
    state.openCreate === true
  )
}

export interface PropertiesEmptyStateCopy {
  title: string
  description: string
}

export function getPropertiesEmptyStateCopy(
  totalProperties: number,
  includeInactive: boolean,
): PropertiesEmptyStateCopy {
  if (totalProperties > 0) {
    return {
      title: 'Sin coincidencias',
      description: 'Prueba con otro nombre, dirección o ciudad.',
    }
  }

  return {
    title: 'Aún no hay propiedades',
    description: includeInactive
      ? 'Crea una propiedad para empezar a organizar sus unidades.'
      : 'No hay propiedades activas. Puedes activar Mostrar archivadas o crear una nueva.',
  }
}
