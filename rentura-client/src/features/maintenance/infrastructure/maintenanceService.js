import apiClient from '../../../shared/infrastructure/http/apiClient'

const endpoint = '/maintenance/tickets'

export const maintenanceService = {
  async list() {
    const { data } = await apiClient.get(endpoint)
    return data
  },
  async createTicket(input) {
    const { data } = await apiClient.post(endpoint, input)
    return data
  },
  async addQuote(ticketId, input) {
    const { data } = await apiClient.post(`${endpoint}/${ticketId}/quotes`, input)
    return data
  },
  async decideQuote(quoteId, decision) {
    const { data } = await apiClient.patch(`${endpoint}/quotes/${quoteId}/decision`, {
      decision,
    })
    return data
  },
  async updateStatus(ticketId, status) {
    const { data } = await apiClient.patch(`${endpoint}/${ticketId}/status`, { status })
    return data
  },
}
