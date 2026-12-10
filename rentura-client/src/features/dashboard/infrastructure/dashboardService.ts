import apiClient from '../../../shared/infrastructure/http/apiClient'
import type { DashboardSummaryDto } from '../types'

export const dashboardService = {
  async getSummary(): Promise<DashboardSummaryDto> {
    const response = await apiClient.get<DashboardSummaryDto>('/dashboard/summary')
    return response.data
  },
}
