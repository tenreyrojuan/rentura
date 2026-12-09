import { useCallback, useEffect, useState } from 'react'
import { propertyService } from '../infrastructure/propertyService'
import { mockProperties } from '../data/mockProperties'

export function useProperties() {
  const useDevelopmentFixtures =
    import.meta.env.DEV && import.meta.env.VITE_USE_MOCK_DATA === 'true'
  const [properties, setProperties] = useState(useDevelopmentFixtures ? mockProperties : [])
  const [includeInactive, setIncludeInactive] = useState(false)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  const load = useCallback(async () => {
    setError('')
    try {
      setProperties(await propertyService.getAll(includeInactive))
    } catch (requestError) {
      setError(
        requestError.response?.data?.message ??
          'No pudimos cargar las propiedades. Intenta nuevamente.',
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
      } catch (requestError) {
        if (active) {
          setError(
            requestError.response?.data?.message ??
              'No pudimos cargar las propiedades. Intenta nuevamente.',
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
    async (action) => {
      setError('')
      try {
        const result = await action()
        await load()
        return result
      } catch (actionError) {
        setError(
          actionError.response?.data?.message ??
            'No se pudo guardar el cambio. Intenta nuevamente.',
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
