import apiClient from '../../../shared/infrastructure/http/apiClient'

export const tenantInvitationService = {
  async verify(token) {
    const { data } = await apiClient.get('/tenant-invitations/verify', {
      params: { token },
    })
    return data
  },

  async accept(input) {
    const { data } = await apiClient.post('/tenant-invitations/accept', input)
    return data
  },
}
