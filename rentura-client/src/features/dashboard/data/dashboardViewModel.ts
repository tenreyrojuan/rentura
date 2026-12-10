import { formatCurrency } from '../../../shared/i18n/locale'
import type { DashboardSummaryDto, DashboardViewModel } from '../types'

export const emptyDashboard: DashboardViewModel = {
  stats: [
    { label: 'Ingresos del mes', value: '—', trend: 'Sin datos', tone: 'green' },
    { label: 'Ocupación', value: '0%', trend: 'Cartera actual', tone: 'green' },
    { label: 'Pagos pendientes', value: '—', trend: 'Sin datos', tone: 'amber' },
    { label: 'Tickets abiertos', value: '0', trend: 'En seguimiento', tone: 'rose' },
  ],
  portfolio: { totalUnits: 0, occupiedUnits: 0, availableUnits: 0, maintenanceUnits: 0 },
  properties: [],
  recentActivity: [],
  incomeHistory: [],
}

export function toDashboardViewModel(
  summary: DashboardSummaryDto,
  fallback: DashboardViewModel = emptyDashboard,
): DashboardViewModel {
  if (!summary?.stats) {
    return fallback
  }

  const { monthlyIncome, occupancy, pendingPayments, openTickets } = summary.stats

  return {
    ...fallback,
    ...summary,
    stats: [
      {
        label: 'Ingresos del mes',
        value: monthlyIncome === null ? '—' : formatCurrency(monthlyIncome),
        trend: monthlyIncome === null ? 'Sin datos' : 'Actualizado',
        tone: 'green',
      },
      { label: 'Ocupación', value: `${occupancy}%`, trend: 'Cartera actual', tone: 'green' },
      {
        label: 'Pagos pendientes',
        value: pendingPayments === null ? '—' : String(pendingPayments),
        trend: 'Revisar',
        tone: 'amber',
      },
      {
        label: 'Tickets abiertos',
        value: String(openTickets),
        trend: 'En seguimiento',
        tone: 'rose',
      },
    ],
  }
}
