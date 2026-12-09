import { formatCurrency } from '../../../shared/i18n/locale'

export function toDashboardViewModel(summary, fallback) {
  if (!summary?.stats || Array.isArray(summary.stats)) return { ...fallback, ...summary }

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
