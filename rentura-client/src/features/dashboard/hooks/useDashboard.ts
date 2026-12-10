import { useEffect, useState } from 'react'
import { getApiErrorMessage } from '../../../shared/infrastructure/http/getApiErrorMessage'
import { emptyDashboard, toDashboardViewModel } from '../data/dashboardViewModel'
import { dashboardService } from '../infrastructure/dashboardService'
import type { DashboardViewModel } from '../types'

interface DashboardRequestState {
  loading: boolean
  error: string | null
}

export interface UseDashboardResult extends DashboardRequestState {
  dashboard: DashboardViewModel
}

export function useDashboard(): UseDashboardResult {
  const [dashboard, setDashboard] = useState<DashboardViewModel>(emptyDashboard)
  const [state, setState] = useState<DashboardRequestState>({ loading: true, error: null })

  useEffect(() => {
    let mounted = true
    dashboardService
      .getSummary()
      .then((data) => {
        if (mounted) {
          setDashboard(toDashboardViewModel(data, emptyDashboard))
        }
      })
      .catch((requestError: unknown) => {
        if (mounted) {
          setState({
            loading: false,
            error: getApiErrorMessage(requestError, 'No se pudo sincronizar el resumen.'),
          })
        }
      })
      .finally(() => {
        if (mounted) {
          setState((current) => ({ ...current, loading: false }))
        }
      })
    return () => {
      mounted = false
    }
  }, [])

  return { dashboard, ...state }
}
