import { useCallback, useEffect, useState } from 'react'
import { getApiErrorMessage } from '../../../shared/infrastructure/http/getApiErrorMessage'
import { maintenanceService } from '../infrastructure/maintenanceService'
import type {
  AddQuoteInput,
  CreateTicketInput,
  MaintenanceTicketView,
  MaintenanceUnitView,
  QuoteDecision,
  UpdateTicketStatusValue,
} from '../types'

export function useMaintenanceTickets() {
  const [tickets, setTickets] = useState<MaintenanceTicketView[]>([])
  const [requestableUnits, setRequestableUnits] = useState<MaintenanceUnitView[]>([])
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
      setError(getApiErrorMessage(loadError, 'No pudimos cargar los tickets. Intenta nuevamente.'))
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
            getApiErrorMessage(loadError, 'No pudimos cargar los tickets. Intenta nuevamente.'),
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
    async (action: () => Promise<unknown>): Promise<boolean> => {
      setActionError('')
      try {
        await action()
        await load()
        return true
      } catch (actionFailure) {
        setActionError(
          getApiErrorMessage(actionFailure, 'No se pudo guardar el cambio. Intenta nuevamente.'),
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
    createTicket: (input: CreateTicketInput) =>
      perform(() => maintenanceService.createTicket(input)),
    addQuote: (ticketId: string, input: AddQuoteInput) =>
      perform(() => maintenanceService.addQuote(ticketId, input)),
    decideQuote: (quoteId: string, decision: QuoteDecision) =>
      perform(() => maintenanceService.decideQuote(quoteId, decision)),
    updateStatus: (ticketId: string, status: UpdateTicketStatusValue) =>
      perform(() => maintenanceService.updateStatus(ticketId, status)),
    reload: load,
  }
}
