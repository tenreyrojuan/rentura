import apiClient from '../../../shared/infrastructure/http/apiClient'

export const tenantService = {
  async getAll() {
    const { data } = await apiClient.get('/tenants')
    return data
  },

  async getInvitations() {
    const { data } = await apiClient.get('/tenants/invitations')
    return data
  },

  async invite(input) {
    const { data } = await apiClient.post('/tenants/invitations', input)
    return data
  },

  async resendInvitation(invitationId) {
    const { data } = await apiClient.post(`/tenants/invitations/${invitationId}/resend`)
    return data
  },

  async cancelInvitation(invitationId) {
    const { data } = await apiClient.delete(`/tenants/invitations/${invitationId}`)
    return data
  },

  async update(tenantId, input) {
    const { data } = await apiClient.patch(`/tenants/${tenantId}`, input)
    return data
  },
}
