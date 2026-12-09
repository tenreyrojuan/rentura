import { useCallback, useEffect, useState } from 'react'
import { maintenanceService } from '../infrastructure/maintenanceService'

export function useMaintenanceTickets() {
  const [tickets, setTickets] = useState([])
  const [requestableUnits, setRequestableUnits] = useState([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [actionError, setActionError] = useState('')

  const load = useCallback(async () => {
    setError('')
    try {
      const result = await maintenanceService.list()
      setTickets(result.tickets)
      setRequestableUnits(result.requestableUnits)
    } catch (loadError) {
      setError(
        loadError.response?.data?.message ?? 'No pudimos cargar los tickets. Intenta nuevamente.',
      )
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    let active = true

    async function loadInitialTickets() {
      try {
        const result = await maintenanceService.list()
        if (active) {
          setTickets(result.tickets)
          setRequestableUnits(result.requestableUnits)
        }
      } catch (loadError) {
        if (active) {
          setError(
            loadError.response?.data?.message ??
              'No pudimos cargar los tickets. Intenta nuevamente.',
          )
        }
      } finally {
        if (active) setLoading(false)
      }
    }

    loadInitialTickets()
    return () => {
      active = false
    }
  }, [])

  const perform = useCallback(
    async (action) => {
      setActionError('')
      try {
        await action()
        await load()
        return true
      } catch (actionFailure) {
        setActionError(
          actionFailure.response?.data?.message ??
            'No se pudo guardar el cambio. Intenta nuevamente.',
        )
        return false
      }
    },
    [load],
  )

  return {
    tickets,
    requestableUnits,
    loading,
    error,
    actionError,
    createTicket: (input) => perform(() => maintenanceService.createTicket(input)),
    addQuote: (ticketId, input) => perform(() => maintenanceService.addQuote(ticketId, input)),
    decideQuote: (quoteId, decision) =>
      perform(() => maintenanceService.decideQuote(quoteId, decision)),
    updateStatus: (ticketId, status) =>
      perform(() => maintenanceService.updateStatus(ticketId, status)),
    reload: load,
  }
}
