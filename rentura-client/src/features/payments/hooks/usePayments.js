import { useCallback, useEffect, useState } from 'react'
import { paymentService } from '../infrastructure/paymentService'

export function usePayments() {
  const [payments, setPayments] = useState([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  const load = useCallback(async () => {
    setError('')
    try {
      setPayments(await paymentService.list())
    } catch (requestError) {
      setError(
        requestError.response?.data?.message ?? 'No pudimos cargar los cargos. Intenta nuevamente.',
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
            requestError.response?.data?.message ??
              'No pudimos cargar los cargos. Intenta nuevamente.',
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
    payments,
    loading,
    error,
    createPayment: (input) => perform(() => paymentService.create(input)),
    updatePayment: (id, input) => perform(() => paymentService.update(id, input)),
    markPaid: (id, reference) => perform(() => paymentService.markPaid(id, reference)),
    cancelPayment: (id) => perform(() => paymentService.cancel(id)),
  }
}
