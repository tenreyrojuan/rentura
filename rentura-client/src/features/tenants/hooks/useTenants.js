import { useCallback, useEffect, useState } from 'react'
import { tenantService } from '../infrastructure/tenantService'

export function useTenants() {
  const [tenants, setTenants] = useState([])
  const [invitations, setInvitations] = useState([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  const load = useCallback(async () => {
    setError('')
    try {
      const [tenantList, invitationList] = await Promise.all([
        tenantService.getAll(),
        tenantService.getInvitations(),
      ])
      setTenants(tenantList)
      setInvitations(invitationList)
    } catch (requestError) {
      setError(
        requestError.response?.data?.message ??
          'No pudimos cargar la información de inquilinos. Intenta nuevamente.',
      )
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    let active = true
    async function bootstrap() {
      try {
        const [tenantList, invitationList] = await Promise.all([
          tenantService.getAll(),
          tenantService.getInvitations(),
        ])
        if (active) {
          setTenants(tenantList)
          setInvitations(invitationList)
        }
      } catch (requestError) {
        if (active) {
          setError(
            requestError.response?.data?.message ??
              'No pudimos cargar la información de inquilinos. Intenta nuevamente.',
          )
        }
      } finally {
        if (active) setLoading(false)
      }
    }
    bootstrap()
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
            'No se pudo completar la acción. Intenta nuevamente.',
        )
        return null
      }
    },
    [load],
  )

  return {
    tenants,
    invitations,
    loading,
    error,
    reload: load,
    inviteTenant: (input) => perform(() => tenantService.invite(input)),
    resendInvitation: (id) => perform(() => tenantService.resendInvitation(id)),
    cancelInvitation: (id) => perform(() => tenantService.cancelInvitation(id)),
    updateTenant: (id, input) => perform(() => tenantService.update(id, input)),
  }
}
