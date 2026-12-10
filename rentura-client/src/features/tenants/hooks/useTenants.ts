import { useCallback, useEffect, useState } from 'react'
import { getApiErrorMessage } from '../../../shared/infrastructure/http/getApiErrorMessage'
import {
  type CancelInvitationResponse,
  type InviteTenantInput,
  type InviteTenantResponse,
  type Tenant,
  type TenantEditableStatus,
  type TenantInvitation,
  type TenantInvitationState,
  type TenantStatus,
  type UpdateTenantInput,
  tenantService,
} from '../infrastructure/tenantService'

export type {
  CancelInvitationResponse,
  InviteTenantInput,
  InviteTenantResponse,
  Tenant,
  TenantEditableStatus,
  TenantInvitation,
  TenantInvitationState,
  TenantStatus,
  UpdateTenantInput,
}

export interface UseTenantsResult {
  tenants: Tenant[]
  invitations: TenantInvitation[]
  loading: boolean
  error: string
  reload: () => Promise<void>
  inviteTenant: (input: InviteTenantInput) => Promise<InviteTenantResponse | null>
  resendInvitation: (id: string) => Promise<InviteTenantResponse | null>
  cancelInvitation: (id: string) => Promise<CancelInvitationResponse | null>
  updateTenant: (id: string, input: UpdateTenantInput) => Promise<Tenant | null>
}

export function useTenants(): UseTenantsResult {
  const [tenants, setTenants] = useState<Tenant[]>([])
  const [invitations, setInvitations] = useState<TenantInvitation[]>([])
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
    } catch (requestError: unknown) {
      setError(
        getApiErrorMessage(
          requestError,
          'No pudimos cargar la información de inquilinos. Intenta nuevamente.',
        ),
      )
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    let active = true
    async function bootstrap(): Promise<void> {
      try {
        const [tenantList, invitationList] = await Promise.all([
          tenantService.getAll(),
          tenantService.getInvitations(),
        ])
        if (active) {
          setTenants(tenantList)
          setInvitations(invitationList)
        }
      } catch (requestError: unknown) {
        if (active) {
          setError(
            getApiErrorMessage(
              requestError,
              'No pudimos cargar la información de inquilinos. Intenta nuevamente.',
            ),
          )
        }
      } finally {
        if (active) setLoading(false)
      }
    }
    void bootstrap()
    return () => {
      active = false
    }
  }, [])

  const perform = useCallback(
    async <TResult>(action: () => Promise<TResult>): Promise<TResult | null> => {
      setError('')
      try {
        const result = await action()
        await load()
        return result
      } catch (actionError: unknown) {
        setError(
          getApiErrorMessage(actionError, 'No se pudo completar la acción. Intenta nuevamente.'),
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
