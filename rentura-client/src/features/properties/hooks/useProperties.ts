import { useCallback, useEffect, useState } from 'react'
import { getApiErrorMessage } from '../../../shared/infrastructure/http/getApiErrorMessage'
import { propertyService } from '../infrastructure/propertyService'
import type {
  CreatePropertyInput,
  CreateUnitInput,
  PropertyListItem,
  UnitListItem,
  UpdatePropertyInput,
  UpdateUnitInput,
} from '../types'

export interface UsePropertiesResult {
  properties: PropertyListItem[]
  loading: boolean
  error: string
  includeInactive: boolean
  setIncludeInactive: (includeInactive: boolean) => void
  reload: () => Promise<void>
  createProperty: (input: CreatePropertyInput) => Promise<PropertyListItem | null>
  updateProperty: (id: string, input: UpdatePropertyInput) => Promise<PropertyListItem | null>
  archiveProperty: (id: string) => Promise<PropertyListItem | null>
  createUnit: (propertyId: string, input: CreateUnitInput) => Promise<UnitListItem | null>
  updateUnit: (unitId: string, input: UpdateUnitInput) => Promise<UnitListItem | null>
  archiveUnit: (unitId: string) => Promise<UnitListItem | null>
}

export function useProperties(): UsePropertiesResult {
  const [properties, setProperties] = useState<PropertyListItem[]>([])
  const [includeInactive, setIncludeInactive] = useState(false)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  const load = useCallback(async () => {
    setError('')
    try {
      setProperties(await propertyService.getAll(includeInactive))
    } catch (requestError: unknown) {
      setError(
        getApiErrorMessage(requestError, 'No pudimos cargar las propiedades. Intenta nuevamente.'),
      )
    } finally {
      setLoading(false)
    }
  }, [includeInactive])

  useEffect(() => {
    let active = true
    async function loadProperties() {
      try {
        const result = await propertyService.getAll(includeInactive)
        if (active) setProperties(result)
      } catch (requestError: unknown) {
        if (active) {
          setError(
            getApiErrorMessage(
              requestError,
              'No pudimos cargar las propiedades. Intenta nuevamente.',
            ),
          )
        }
      } finally {
        if (active) setLoading(false)
      }
    }
    loadProperties()
    return () => {
      active = false
    }
  }, [includeInactive])

  const perform = useCallback(
    async <T>(action: () => Promise<T>): Promise<T | null> => {
      setError('')
      try {
        const result = await action()
        await load()
        return result
      } catch (actionError: unknown) {
        setError(
          getApiErrorMessage(actionError, 'No se pudo guardar el cambio. Intenta nuevamente.'),
        )
        return null
      }
    },
    [load],
  )

  return {
    properties,
    loading,
    error,
    includeInactive,
    setIncludeInactive,
    reload: load,
    createProperty: (input) => perform(() => propertyService.create(input)),
    updateProperty: (id, input) => perform(() => propertyService.update(id, input)),
    archiveProperty: (id) => perform(() => propertyService.archive(id)),
    createUnit: (propertyId, input) => perform(() => propertyService.createUnit(propertyId, input)),
    updateUnit: (unitId, input) => perform(() => propertyService.updateUnit(unitId, input)),
    archiveUnit: (unitId) => perform(() => propertyService.archiveUnit(unitId)),
  }
}
