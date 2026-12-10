import apiClient from '../../../shared/infrastructure/http/apiClient'

export type TenantStatus = 'ACTIVE' | 'INVITED' | 'SUSPENDED'

export type TenantEditableStatus = Extract<TenantStatus, 'ACTIVE' | 'SUSPENDED'>

export type TenantInvitationState = 'PENDING' | 'ACCEPTED' | 'REVOKED' | 'EXPIRED'

export interface Tenant {
  id: string
  name: string
  email: string
  status: TenantStatus
  activeLeaseCount: number
  joinedAt: string
}

export interface TenantInvitation {
  id: string
  name: string
  email: string
  status: TenantInvitationState
  expiresAt: string
  createdAt: string
}

export interface InviteTenantInput {
  name: string
  email: string
}

export interface InviteTenantResponse {
  invitation: TenantInvitation
  emailSent: boolean
  inviteUrl?: string
}

export interface CancelInvitationResponse {
  success: boolean
}

export interface UpdateTenantInput {
  name?: string
  status?: TenantEditableStatus
}

export const tenantService = {
  async getAll(): Promise<Tenant[]> {
    const { data } = await apiClient.get<Tenant[]>('/tenants')
    return data
  },

  async getInvitations(): Promise<TenantInvitation[]> {
    const { data } = await apiClient.get<TenantInvitation[]>('/tenants/invitations')
    return data
  },

  async invite(input: InviteTenantInput): Promise<InviteTenantResponse> {
    const { data } = await apiClient.post<InviteTenantResponse>('/tenants/invitations', input)
    return data
  },

  async resendInvitation(invitationId: string): Promise<InviteTenantResponse> {
    const { data } = await apiClient.post<InviteTenantResponse>(
      `/tenants/invitations/${invitationId}/resend`,
    )
    return data
  },

  async cancelInvitation(invitationId: string): Promise<CancelInvitationResponse> {
    const { data } = await apiClient.delete<CancelInvitationResponse>(
      `/tenants/invitations/${invitationId}`,
    )
    return data
  },

  async update(tenantId: string, input: UpdateTenantInput): Promise<Tenant> {
    const { data } = await apiClient.patch<Tenant>(`/tenants/${tenantId}`, input)
    return data
  },
}
