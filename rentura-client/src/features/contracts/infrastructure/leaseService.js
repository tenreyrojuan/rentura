import apiClient from '../../../shared/infrastructure/http/apiClient'

export const leaseService = {
  async list() {
    const { data } = await apiClient.get('/leases')
    return data
  },
}
