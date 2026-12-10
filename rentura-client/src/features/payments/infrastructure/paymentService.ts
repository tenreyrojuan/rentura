import apiClient from '../../../shared/infrastructure/http/apiClient'
import type { CreatePaymentInput, PaymentView, UpdatePaymentInput } from '../types'

const endpoint = '/payments'

export const paymentService = {
  async list(): Promise<PaymentView[]> {
    const { data } = await apiClient.get<PaymentView[]>(endpoint)
    return data
  },
  async create(input: CreatePaymentInput): Promise<PaymentView> {
    const { data } = await apiClient.post<PaymentView>(endpoint, input)
    return data
  },
  async update(paymentId: string, input: UpdatePaymentInput): Promise<PaymentView> {
    const { data } = await apiClient.patch<PaymentView>(`${endpoint}/${paymentId}`, input)
    return data
  },
  async markPaid(paymentId: string, reference?: string): Promise<PaymentView> {
    const { data } = await apiClient.post<PaymentView>(`${endpoint}/${paymentId}/mark-paid`, {
      reference,
    })
    return data
  },
  async cancel(paymentId: string): Promise<PaymentView> {
    const { data } = await apiClient.delete<PaymentView>(`${endpoint}/${paymentId}`)
    return data
  },
}
