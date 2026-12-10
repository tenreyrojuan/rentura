import { useCallback, useEffect, useState } from 'react'
import { getApiErrorMessage } from '../../../shared/infrastructure/http/getApiErrorMessage'
import {
  type AcceptTenantInvitationRequest,
  type AcceptTenantInvitationResponse,
  type TenantInvitationVerification,
  tenantInvitationService,
} from '../infrastructure/tenantInvitationService'

export type AcceptInvitationInput = Omit<AcceptTenantInvitationRequest, 'token'>

export interface UseTenantInvitationResult {
  verification: TenantInvitationVerification | null
  loading: boolean
  error: string
  accept: (input: AcceptInvitationInput) => Promise<AcceptTenantInvitationResponse | null>
  clearError: () => void
}

export function useTenantInvitation(token: string | null): UseTenantInvitationResult {
  const [verification, setVerification] = useState<TenantInvitationVerification | null>(null)
  const [loading, setLoading] = useState<boolean>(Boolean(token))
  const [error, setError] = useState<string>(
    token ? '' : 'El enlace de invitación no es válido o ha expirado.',
  )

  useEffect(() => {
    if (!token) return
    const invitationToken = token

    let active = true
    async function verify() {
      try {
        const result = await tenantInvitationService.verify(invitationToken)
        if (active) setVerification(result)
      } catch (requestError) {
        if (active) {
          setError(
            getApiErrorMessage(
              requestError,
              'No pudimos verificar la invitación. Solicita una nueva.',
            ),
          )
        }
      } finally {
        if (active) setLoading(false)
      }
    }
    void verify()
    return () => {
      active = false
    }
  }, [token])

  const accept = useCallback(
    async (input: AcceptInvitationInput): Promise<AcceptTenantInvitationResponse | null> => {
      if (!token) {
        setError('El enlace de invitación no es válido o ha expirado.')
        return null
      }
      setError('')
      try {
        return await tenantInvitationService.accept({ token, ...input })
      } catch (requestError) {
        setError(
          getApiErrorMessage(
            requestError,
            'No pudimos aceptar la invitación. Intenta nuevamente.',
          ),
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
