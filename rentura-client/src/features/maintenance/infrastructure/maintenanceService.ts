import apiClient from '../../../shared/infrastructure/http/apiClient'
import type {
  AddQuoteInput,
  CreateTicketInput,
  MaintenanceTicketsResponse,
  MaintenanceTicketView,
  QuoteDecision,
  TicketQuoteView,
  UpdateTicketStatusValue,
} from '../types'

const endpoint = '/maintenance/tickets'

export const maintenanceService = {
  async list(): Promise<MaintenanceTicketsResponse> {
    const { data } = await apiClient.get<MaintenanceTicketsResponse>(endpoint)
    return data
  },
  async createTicket(input: CreateTicketInput): Promise<MaintenanceTicketView> {
    const { data } = await apiClient.post<MaintenanceTicketView>(endpoint, input)
    return data
  },
  async addQuote(ticketId: string, input: AddQuoteInput): Promise<TicketQuoteView> {
    const { data } = await apiClient.post<TicketQuoteView>(`${endpoint}/${ticketId}/quotes`, input)
    return data
  },
  async decideQuote(quoteId: string, decision: QuoteDecision): Promise<TicketQuoteView> {
    const { data } = await apiClient.patch<TicketQuoteView>(
      `${endpoint}/quotes/${quoteId}/decision`,
      { decision },
    )
    return data
  },
  async updateStatus(
    ticketId: string,
    status: UpdateTicketStatusValue,
  ): Promise<MaintenanceTicketView> {
    const { data } = await apiClient.patch<MaintenanceTicketView>(
      `${endpoint}/${ticketId}/status`,
      {
        status,
      },
    )
    return data
  },
}
