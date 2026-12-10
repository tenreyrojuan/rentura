import apiClient from '../../../shared/infrastructure/http/apiClient'

export interface TenantInvitationVerification {
  id: string
  email: string
  name: string
  accountExists: boolean
  expiresAt: string
}

export interface AcceptTenantInvitationRequest {
  token: string
  password?: string
}

export interface AcceptTenantInvitationResponse {
  email: string
}

export const tenantInvitationService = {
  async verify(token: string): Promise<TenantInvitationVerification> {
    const { data } = await apiClient.get<TenantInvitationVerification>(
      '/tenant-invitations/verify',
      {
        params: { token },
      },
    )
    return data
  },

  async accept(input: AcceptTenantInvitationRequest): Promise<AcceptTenantInvitationResponse> {
    const { data } = await apiClient.post<AcceptTenantInvitationResponse>(
      '/tenant-invitations/accept',
      input,
    )
    return data
  },
}
