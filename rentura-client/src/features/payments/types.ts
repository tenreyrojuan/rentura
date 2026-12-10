export type PaymentCategory = 'RENT' | 'DEPOSIT' | 'UTILITY' | 'MAINTENANCE' | 'OTHER'

export type PaymentStatus = 'PENDING' | 'PAID' | 'CANCELLED'

export type UtilityProvider = 'EDET' | 'SAT' | 'NATURGY_NOA' | 'OTHER'

export type PaymentFilter = 'ALL' | 'PENDING' | 'OVERDUE' | 'PAID' | 'CANCELLED'

export interface PaymentTenantView {
  id: string
  name: string
  email: string
}

export interface PaymentView {
  id: string
  category: PaymentCategory
  provider: string
  periodLabel: string
  description: string | null
  amount: number
  currency: string
  dueAt: string
  paidAt: string | null
  reference: string | null
  status: PaymentStatus
  isOverdue: boolean
  leaseId: string
  propertyName: string
  unitNumber: string
  tenant: PaymentTenantView
  createdAt: string
}

export interface CreatePaymentInput {
  leaseId: string
  category?: PaymentCategory
  provider?: string
  periodLabel: string
  description?: string
  amount?: number
  dueAt?: string
  reference?: string
}

export interface UpdatePaymentInput {
  description?: string
  amount?: number
  dueAt?: string
  reference?: string
}
