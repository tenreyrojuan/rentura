import { useEffect, useState } from 'react'
import { dashboardService } from '../infrastructure/dashboardService'
import { emptyDashboard, mockDashboard } from '../data/mockDashboard'
import { toDashboardViewModel } from '../data/dashboardViewModel'

export function useDashboard() {
  const demoMode = import.meta.env.DEV && import.meta.env.VITE_USE_MOCK_DATA === 'true'
  const fallback = demoMode ? mockDashboard : emptyDashboard
  const [dashboard, setDashboard] = useState(fallback)
  const [state, setState] = useState({ loading: true, error: null })

  useEffect(() => {
    let mounted = true
    dashboardService
      .getSummary()
      .then((data) => mounted && setDashboard(toDashboardViewModel(data, fallback)))
      .catch(
        () => mounted && setState({ loading: false, error: 'No se pudo sincronizar el resumen.' }),
      )
      .finally(() => mounted && setState((current) => ({ ...current, loading: false })))
    return () => {
      mounted = false
    }
  }, [fallback])

  return { dashboard, ...state }
}
