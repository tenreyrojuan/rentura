import type { PaymentFilter, PaymentView } from '../types'

export interface PaymentStats {
  pendingCount: number
  paidTotal: number
}

/** Filters payments by status or overdue state. */
export function filterPayments(
  payments: readonly PaymentView[],
  filter: PaymentFilter,
): PaymentView[] {
  if (filter === 'ALL') return [...payments]
  if (filter === 'OVERDUE') return payments.filter((payment) => payment.isOverdue)
  return payments.filter((payment) => payment.status === filter)
}

/** Computes summary counters and paid totals for the payments stat strip. */
export function buildPaymentStats(payments: readonly PaymentView[]): PaymentStats {
  let pendingCount = 0
  let paidTotal = 0

  for (const payment of payments) {
    if (payment.status === 'PENDING') {
      pendingCount += 1
    } else if (payment.status === 'PAID') {
      paidTotal += payment.amount
    }
  }

  return { pendingCount, paidTotal }
}
