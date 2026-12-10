import { useEffect, useState } from 'react'
import { CirclePlus } from 'lucide-react'
import { useLocation, useNavigate } from 'react-router-dom'
import { EmptyState } from '../../../shared/components/EmptyState'
import { Button } from '../../../shared/components/ui/Button'
import { Notice } from '../../../shared/components/ui/Notice'
import { SearchField } from '../../../shared/components/ui/SearchField'
import { SectionHeader } from '../../../shared/components/ui/SectionHeader'
import { StatStrip } from '../../../shared/components/ui/StatStrip'
import { WorkspaceSkeleton } from '../../../shared/components/ui/WorkspaceSkeleton'
import { PropertyCard } from '../components/PropertyCard'
import { PropertyFormCard } from '../components/PropertyFormCard'
import { UnitsSection } from '../components/UnitsSection'
import {
  buildPropertiesSummary,
  filterProperties,
  getPropertiesEmptyStateCopy,
  shouldOpenCreateFromState,
} from '../domain/propertyPortfolio'
import { useProperties } from '../hooks/useProperties'
import type { CreatePropertyInput, PropertyListItem } from '../types'

export function PropertiesPage() {
  const location = useLocation()
  const navigate = useNavigate()
  const {
    properties,
    loading,
    error,
    includeInactive,
    setIncludeInactive,
    createProperty,
    updateProperty,
    archiveProperty,
  } = useProperties()
  const [showPropertyForm, setShowPropertyForm] = useState(() =>
    shouldOpenCreateFromState(location.state),
  )
  const [editingProperty, setEditingProperty] = useState<PropertyListItem | null>(null)
  const [unitProperty, setUnitProperty] = useState<PropertyListItem | null>(null)
  const [archiveConfirmation, setArchiveConfirmation] = useState<string | null>(null)
  const [searchQuery, setSearchQuery] = useState('')

  const summary = buildPropertiesSummary(properties)
  const visibleProperties = filterProperties(properties, searchQuery)
  const emptyStateCopy = getPropertiesEmptyStateCopy(properties.length, includeInactive)

  useEffect(() => {
    if (shouldOpenCreateFromState(location.state)) {
      navigate(location.pathname, { replace: true, state: null })
    }
  }, [location.pathname, location.state, navigate])

  async function submitProperty(values: CreatePropertyInput) {
    const result = editingProperty
      ? await updateProperty(editingProperty.id, values)
      : await createProperty(values)
    if (result) {
      setShowPropertyForm(false)
      setEditingProperty(null)
    }
  }

  async function togglePropertyArchive(property: PropertyListItem) {
    const result =
      property.status === 'ACTIVE'
        ? await archiveProperty(property.id)
        : await updateProperty(property.id, { status: 'ACTIVE' })
    if (result) setArchiveConfirmation(null)
  }

  if (loading) {
    return <WorkspaceSkeleton label="Cargando propiedades…" />
  }

  return (
    <section className="mx-auto max-w-360 space-y-6 px-5 py-8 sm:space-y-8 sm:px-8 lg:px-12">
      <SectionHeader
        as="h1"
        description="Administra inmuebles y sus unidades desde tu organización."
        title="Mis propiedades"
      >
        <Button
          onClick={() => {
            setEditingProperty(null)
            setShowPropertyForm((current) => !current)
          }}
        >
          <CirclePlus
            aria-hidden="true"
            size={17}
            strokeWidth={1.8}
          />
          Nueva propiedad
        </Button>
      </SectionHeader>

      {error && <Notice kind="error">{error}</Notice>}

      {(showPropertyForm || editingProperty) && (
        <PropertyFormCard
          key={editingProperty?.id ?? 'new-property'}
          initialValues={editingProperty}
          onCancel={() => {
            setShowPropertyForm(false)
            setEditingProperty(null)
          }}
          onSubmit={submitProperty}
        />
      )}

      {unitProperty && (
        <UnitsSection
          key={unitProperty.id}
          onClose={() => setUnitProperty(null)}
          property={unitProperty}
        />
      )}

      <StatStrip
        items={summary.statItems}
        label="Resumen de cartera"
      />

      <section aria-label="Listado de propiedades">
        <div className="mb-4 grid gap-3 sm:grid-cols-[minmax(0,1fr)_auto] sm:items-end">
          <SearchField
            className="sm:max-w-md"
            id="property-search"
            label="Buscar propiedades"
            onChange={(event) => setSearchQuery(event.target.value)}
            placeholder="Nombre, dirección o ciudad"
            value={searchQuery}
          />
          <label className="inline-flex min-h-11 cursor-pointer items-center gap-2 text-sm text-(--text-secondary)">
            <input
              checked={includeInactive}
              className="size-4 accent-(--brand-forest)"
              onChange={(event) => setIncludeInactive(event.target.checked)}
              type="checkbox"
            />
            Mostrar archivadas
          </label>
        </div>
        {visibleProperties.length ? (
          <div className="divide-y divide-(--border) border-y border-(--border)">
            {visibleProperties.map((property) => (
              <PropertyCard
                key={property.id}
                onArchive={() => togglePropertyArchive(property)}
                onCancelArchive={() => setArchiveConfirmation(null)}
                onEdit={() => {
                  setShowPropertyForm(false)
                  setEditingProperty(property)
                }}
                onManageUnits={() => setUnitProperty(property)}
                onRequestArchive={() => setArchiveConfirmation(property.id)}
                property={property}
                showArchiveConfirmation={archiveConfirmation === property.id}
              />
            ))}
          </div>
        ) : (
          <EmptyState
            description={emptyStateCopy.description}
            title={emptyStateCopy.title}
          />
        )}
      </section>
    </section>
  )
}
