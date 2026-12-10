import { PropertySummaryRow } from '../../../shared/components/PropertySummaryRow'
import { Button } from '../../../shared/components/ui/Button'
import { propertyStatusMeta } from '../domain/propertyMeta'
import { calculatePropertyOccupancy } from '../domain/propertyPortfolio'
import type { PropertyListItem } from '../types'

export interface PropertyCardProps {
  property: PropertyListItem
  onEdit: () => void
  onManageUnits: () => void
  onArchive: () => void
  onRequestArchive: () => void
  onCancelArchive: () => void
  showArchiveConfirmation: boolean
}

export function PropertyCard({
  property,
  onEdit,
  onManageUnits,
  onArchive,
  onRequestArchive,
  onCancelArchive,
  showArchiveConfirmation,
}: PropertyCardProps) {
  const occupancy = calculatePropertyOccupancy(property)
  const statusMeta = propertyStatusMeta[property.status]

  return (
    <PropertySummaryRow
      actions={
        <>
          <Button
            onClick={onEdit}
            size="sm"
            variant="secondary"
          >
            Editar propiedad
          </Button>
          <Button
            onClick={onManageUnits}
            size="sm"
            variant="secondary"
          >
            Administrar unidades
          </Button>
          {property.status === 'ACTIVE' ? (
            showArchiveConfirmation ? (
              <span className="ml-auto inline-flex flex-wrap items-center gap-2 text-xs">
                <span className="text-(--text-secondary)">¿Archivar esta propiedad?</span>
                <Button
                  onClick={onArchive}
                  size="sm"
                  variant="danger"
                >
                  Confirmar
                </Button>
                <Button
                  onClick={onCancelArchive}
                  size="sm"
                  variant="ghost"
                >
                  No, volver
                </Button>
              </span>
            ) : (
              <Button
                className="ml-auto"
                onClick={onRequestArchive}
                size="sm"
                variant="ghost"
              >
                Archivar
              </Button>
            )
          ) : (
            <Button
              className="ml-auto"
              onClick={onArchive}
              size="sm"
              variant="secondary"
            >
              Reactivar
            </Button>
          )}
        </>
      }
      address={`${property.address}, ${property.city}`}
      className="py-5"
      metrics={[
        { label: 'Unidades', value: property.units },
        { label: 'Ocupadas', value: property.occupied },
        { label: 'Ocupación', value: `${occupancy}%` },
      ]}
      name={property.name}
      statusLabel={statusMeta.label}
      statusTone={statusMeta.tone}
    />
  )
}
