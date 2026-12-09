import apiClient from '../../../shared/infrastructure/http/apiClient'

const endpoint = '/payments'

export const paymentService = {
  async list() {
    const { data } = await apiClient.get(endpoint)
    return data
  },
  async create(input) {
    const { data } = await apiClient.post(endpoint, input)
    return data
  },
  async update(paymentId, input) {
    const { data } = await apiClient.patch(`${endpoint}/${paymentId}`, input)
    return data
  },
  async markPaid(paymentId, reference) {
    const { data } = await apiClient.post(`${endpoint}/${paymentId}/mark-paid`, { reference })
    return data
  },
  async cancel(paymentId) {
    const { data } = await apiClient.delete(`${endpoint}/${paymentId}`)
    return data
  },
}
