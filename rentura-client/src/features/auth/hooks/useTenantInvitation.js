import { useCallback, useEffect, useState } from 'react'
import { tenantInvitationService } from '../infrastructure/tenantInvitationService'

export function useTenantInvitation(token) {
  const [verification, setVerification] = useState(null)
  const [loading, setLoading] = useState(Boolean(token))
  const [error, setError] = useState(
    token ? '' : 'El enlace de invitación no es válido o ha expirado.',
  )

  useEffect(() => {
    if (!token) return

    let active = true
    async function verify() {
      try {
        const result = await tenantInvitationService.verify(token)
        if (active) setVerification(result)
      } catch (requestError) {
        if (active) {
          setError(
            requestError.response?.data?.message ??
              'No pudimos verificar la invitación. Solicita una nueva.',
          )
        }
      } finally {
        if (active) setLoading(false)
      }
    }
    verify()
    return () => {
      active = false
    }
  }, [token])

  const accept = useCallback(
    async (input) => {
      setError('')
      try {
        return await tenantInvitationService.accept({ token, ...input })
      } catch (requestError) {
        setError(
          requestError.response?.data?.message ??
            'No pudimos aceptar la invitación. Intenta nuevamente.',
        )
        return null
      }
    },
    [token],
  )

  const clearError = useCallback(() => setError(''), [])

  return {
    verification,
    loading,
    error,
    accept,
    clearError,
  }
}
