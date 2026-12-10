import { useCallback, useEffect, useState } from 'react'
import { Layers3, X } from 'lucide-react'
import { EmptyState } from '../../../shared/components/EmptyState'
import { Card, CardBody, CardHeader } from '../../../shared/components/ui/Card'
import { IconButton } from '../../../shared/components/ui/IconButton'
import { Notice } from '../../../shared/components/ui/Notice'
import { Spinner } from '../../../shared/components/ui/Spinner'
import { getApiErrorMessage } from '../../../shared/infrastructure/http/getApiErrorMessage'
import { propertyService } from '../infrastructure/propertyService'
import type { PropertyListItem, UnitListItem } from '../types'
import { UnitCreateForm } from './UnitCreateForm'
import { UnitRow } from './UnitRow'

export interface UnitsSectionProps {
  property: PropertyListItem
  onClose: () => void
}

export function UnitsSection({ property, onClose }: UnitsSectionProps) {
  const [units, setUnits] = useState<UnitListItem[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [includeInactive, setIncludeInactive] = useState(false)

  const loadUnits = useCallback(async () => {
    setError('')
    try {
      setUnits(await propertyService.listUnits(property.id, includeInactive))
    } catch (requestError: unknown) {
      setError(
        getApiErrorMessage(requestError, 'No pudimos cargar las unidades. Intenta nuevamente.'),
      )
    } finally {
      setLoading(false)
    }
  }, [includeInactive, property.id])

  useEffect(() => {
    let active = true
    async function load() {
      try {
        const result = await propertyService.listUnits(property.id, includeInactive)
        if (active) setUnits(result)
      } catch (requestError: unknown) {
        if (active) {
          setError(
            getApiErrorMessage(requestError, 'No pudimos cargar las unidades. Intenta nuevamente.'),
          )
        }
      } finally {
        if (active) setLoading(false)
      }
    }
    load()
    return () => {
      active = false
    }
  }, [includeInactive, property.id])

  async function perform(action: () => Promise<unknown>): Promise<boolean> {
    setError('')
    try {
      await action()
      await loadUnits()
      return true
    } catch (requestError: unknown) {
      setError(
        getApiErrorMessage(requestError, 'No se pudo guardar el cambio. Intenta nuevamente.'),
      )
      return false
    }
  }

  return (
    <Card aria-label={`Unidades de ${property.name}`}>
      <CardHeader>
        <div className="flex items-start justify-between gap-3">
          <div className="flex items-start gap-3">
            <span className="grid size-10 place-items-center bg-(--muted) text-(--brand-green)">
              <Layers3
                aria-hidden="true"
                size={19}
                strokeWidth={1.8}
              />
            </span>
            <div>
              <h3 className=" text-xl  text-(--brand-ink)">Unidades · {property.name}</h3>
              <p className="mt-1 text-sm text-(--text-secondary)">
                Administra alquiler y disponibilidad.
              </p>
            </div>
          </div>
          <IconButton
            label="Cerrar administración de unidades"
            onClick={onClose}
          >
            <X
              aria-hidden="true"
              size={18}
            />
          </IconButton>
        </div>
      </CardHeader>
      <CardBody>
        <UnitCreateForm
          disabled={property.status !== 'ACTIVE'}
          onCreate={(input) => perform(() => propertyService.createUnit(property.id, input))}
        />
        <label className="mt-4 inline-flex cursor-pointer items-center gap-2 text-sm text-(--text-secondary)">
          <input
            checked={includeInactive}
            className="size-4 accent-(--brand-forest)"
            onChange={(event) => setIncludeInactive(event.target.checked)}
            type="checkbox"
          />
          Mostrar unidades archivadas
        </label>
        {error && (
          <Notice
            className="mt-4"
            kind="error"
          >
            {error}
          </Notice>
        )}
        {loading ? (
          <Spinner
            className="mt-4"
            label="Cargando unidades…"
          />
        ) : units.length ? (
          <ul className="mt-4 divide-y divide-(--border)">
            {units.map((unit) => (
              <UnitRow
                key={unit.id}
                onArchive={() => perform(() => propertyService.archiveUnit(unit.id))}
                onReactivate={() =>
                  perform(() => propertyService.updateUnit(unit.id, { status: 'AVAILABLE' }))
                }
                onSave={(input) => perform(() => propertyService.updateUnit(unit.id, input))}
                unit={unit}
              />
            ))}
          </ul>
        ) : (
          <EmptyState
            className="mt-4"
            description="Agrega las unidades para llevar su estado de ocupación."
            title="Esta propiedad aún no tiene unidades"
          />
        )}
      </CardBody>
    </Card>
  )
}
