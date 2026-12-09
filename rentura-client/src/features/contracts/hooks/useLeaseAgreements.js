import { useEffect, useState } from 'react'
import { leaseService } from '../infrastructure/leaseService'

export function useLeaseAgreements() {
  const [leases, setLeases] = useState([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    let active = true

    async function loadLeases() {
      try {
        const data = await leaseService.list()
        if (active) setLeases(data)
      } catch (requestError) {
        if (active) {
          setError(
            requestError.response?.data?.message ??
              'No pudimos cargar los contratos. Intenta nuevamente.',
          )
        }
      } finally {
        if (active) setLoading(false)
      }
    }

    loadLeases()
    return () => {
      active = false
    }
  }, [])

  return { leases, loading, error }
}
