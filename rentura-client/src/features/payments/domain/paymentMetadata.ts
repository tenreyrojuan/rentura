import type { BadgeVariant } from '../../../shared/components/ui/Badge'
import type { PaymentCategory, PaymentFilter, PaymentView, UtilityProvider } from '../types'

export const categoryLabels: Record<PaymentCategory, string> = {
  RENT: 'Alquiler',
  DEPOSIT: 'Depósito',
  UTILITY: 'Servicio',
  MAINTENANCE: 'Mantenimiento',
  OTHER: 'Otro cargo',
}

export const providerLabels: Record<UtilityProvider, string> = {
  EDET: 'EDET',
  SAT: 'SAT',
  NATURGY_NOA: 'Naturgy NOA',
  OTHER: 'Otro servicio',
}

export interface PaymentFilterOption {
  value: PaymentFilter
  label: string
}

export const paymentFilterOptions: readonly PaymentFilterOption[] = [
  { value: 'ALL', label: 'Todos' },
  { value: 'PENDING', label: 'Pendientes' },
  { value: 'OVERDUE', label: 'Vencidos' },
  { value: 'PAID', label: 'Recibidos' },
  { value: 'CANCELLED', label: 'Cancelados' },
]

export interface PaymentStatusMeta {
  label: string
  variant: BadgeVariant
}

/** Resolves the Spanish status label and badge variant for a payment view. */
export function getPaymentStatusMeta(payment: PaymentView): PaymentStatusMeta {
  if (payment.status === 'PAID') return { label: 'Recibido', variant: 'green' }
  if (payment.status === 'CANCELLED') return { label: 'Cancelado', variant: 'slate' }
  if (payment.isOverdue) return { label: 'Vencido', variant: 'rose' }
  return { label: 'Pendiente', variant: 'amber' }
}

/** Returns the display title for a payment based on its category or utility provider. */
export function getPaymentCategoryTitle(payment: PaymentView): string {
  return payment.category === 'UTILITY'
    ? payment.provider || 'Servicio'
    : categoryLabels[payment.category]
}
