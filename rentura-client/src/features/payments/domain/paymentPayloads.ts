import type { CreatePaymentInput, PaymentCategory, PaymentView, UpdatePaymentInput } from '../types'
import { getCurrentPeriod, toDateInputValue } from './paymentFormatting'

export interface CreatePaymentFormValues {
  leaseId: string
  category: PaymentCategory
  periodLabel: string
  provider: string
  dueAt?: string
  amount?: string
  description?: string
}

export interface PaymentEditFormValues {
  amount: number | string
  dueAt: string
  description: string
  reference: string
}

/** Returns default form values for creating a new payment charge. */
export function getCreatePaymentDefaultValues(referenceDate?: Date): CreatePaymentFormValues {
  return {
    category: 'RENT',
    periodLabel: getCurrentPeriod(referenceDate),
    provider: '',
    leaseId: '',
  }
}

/** Normalizes create-payment form values into an API payload. */
export function buildCreatePaymentPayload(values: CreatePaymentFormValues): CreatePaymentInput {
  return {
    ...values,
    amount: values.amount === '' || values.amount === undefined ? undefined : Number(values.amount),
    dueAt: values.dueAt || undefined,
    provider: values.provider ?? '',
  }
}

/** Returns default form values for editing an existing payment charge. */
export function getEditPaymentDefaultValues(payment: PaymentView): PaymentEditFormValues {
  return {
    amount: payment.amount,
    dueAt: toDateInputValue(payment.dueAt),
    description: payment.description ?? '',
    reference: payment.reference ?? '',
  }
}

/** Normalizes edit-payment form values into an API update payload. */
export function buildUpdatePaymentPayload(
  values: PaymentEditFormValues,
  category: PaymentCategory,
): UpdatePaymentInput {
  return {
    amount: Number(values.amount),
    ...(category === 'RENT' ? {} : { dueAt: new Date(`${values.dueAt}T12:00:00`).toISOString() }),
    description: values.description,
    reference: values.reference,
  }
}
