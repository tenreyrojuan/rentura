import { useEffect, useState } from 'react'
import { getApiErrorMessage } from '../../../shared/infrastructure/http/getApiErrorMessage'
import {
  type AdjustmentIndex,
  type CreateLeaseInput,
  type LeaseAgreement,
  type LeaseStatus,
  type LeaseTenant,
  type LeaseUnit,
  type RoundingRule,
  type UpdateLeaseInput,
  leaseService,
} from '../infrastructure/leaseService'

export type {
  AdjustmentIndex,
  CreateLeaseInput,
  LeaseAgreement,
  LeaseStatus,
  LeaseTenant,
  LeaseUnit,
  RoundingRule,
  UpdateLeaseInput,
}

export interface UseLeaseAgreementsResult {
  leases: LeaseAgreement[]
  loading: boolean
  error: string
}

export function useLeaseAgreements(): UseLeaseAgreementsResult {
  const [leases, setLeases] = useState<LeaseAgreement[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    let active = true

    async function loadLeases(): Promise<void> {
      try {
        const data = await leaseService.list()
        if (active) setLeases(data)
      } catch (requestError: unknown) {
        if (active) {
          setError(
            getApiErrorMessage(
              requestError,
              'No pudimos cargar los contratos. Intenta nuevamente.',
            ),
          )
        }
      } finally {
        if (active) setLoading(false)
      }
    }

    void loadLeases()
    return () => {
      active = false
    }
  }, [])

  return { leases, loading, error }
}
