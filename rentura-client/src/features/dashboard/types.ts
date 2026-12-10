export type StatTone = 'green' | 'amber' | 'rose'

export interface DashboardStatsDto {
  monthlyIncome: number | null
  occupancy: number
  pendingPayments: number | null
  openTickets: number
}

export interface DashboardPortfolio {
  totalUnits: number
  occupiedUnits: number
  availableUnits: number
  maintenanceUnits: number
}

export interface DashboardPropertySummary {
  id: string
  name: string
  address: string
  units: number
  occupancy: number
  revenue?: string | number | null
}

export interface DashboardActivityItem {
  type?: string
  title: string
  description: string
  date: string
  value: string
  tone?: string
}

export interface DashboardIncomePoint {
  month: string
  amount: number
}

export interface DashboardSummaryDto {
  stats: DashboardStatsDto
  portfolio: DashboardPortfolio
  properties: DashboardPropertySummary[]
  recentActivity: DashboardActivityItem[]
  incomeHistory: DashboardIncomePoint[]
}

export interface DashboardStatCardItem {
  label: string
  value: string
  trend: string
  tone: StatTone
}

export interface DashboardViewModel {
  stats: DashboardStatCardItem[]
  portfolio: DashboardPortfolio
  properties: DashboardPropertySummary[]
  recentActivity: DashboardActivityItem[]
  incomeHistory: DashboardIncomePoint[]
}
