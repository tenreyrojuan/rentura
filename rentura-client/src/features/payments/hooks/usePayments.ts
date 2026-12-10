import { useCallback, useEffect, useState } from 'react'
import { getApiErrorMessage } from '../../../shared/infrastructure/http/getApiErrorMessage'
import { paymentService } from '../infrastructure/paymentService'
import type { CreatePaymentInput, PaymentView, UpdatePaymentInput } from '../types'

export function usePayments() {
  const [payments, setPayments] = useState<PaymentView[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  const load = useCallback(async () => {
    setError('')
    try {
      setPayments(await paymentService.list())
    } catch (requestError) {
      setError(
        getApiErrorMessage(requestError, 'No pudimos cargar los cargos. Intenta nuevamente.'),
      )
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    let active = true
    async function loadPayments() {
      try {
        const result = await paymentService.list()
        if (active) setPayments(result)
      } catch (requestError) {
        if (active) {
          setError(
            getApiErrorMessage(requestError, 'No pudimos cargar los cargos. Intenta nuevamente.'),
          )
        }
      } finally {
        if (active) setLoading(false)
      }
    }
    loadPayments()
    return () => {
      active = false
    }
  }, [])

  const perform = useCallback(
    async <T>(action: () => Promise<T>): Promise<T | null> => {
      setError('')
      try {
        const result = await action()
        await load()
        return result
      } catch (actionError) {
        setError(
          getApiErrorMessage(actionError, 'No se pudo guardar el cambio. Intenta nuevamente.'),
        )
        return null
      }
    },
    [load],
  )

  return {
    payments,
    loading,
    error,
    createPayment: (input: CreatePaymentInput) => perform(() => paymentService.create(input)),
    updatePayment: (id: string, input: UpdatePaymentInput) =>
      perform(() => paymentService.update(id, input)),
    markPaid: (id: string, reference?: string) =>
      perform(() => paymentService.markPaid(id, reference)),
    cancelPayment: (id: string) => perform(() => paymentService.cancel(id)),
  }
}
