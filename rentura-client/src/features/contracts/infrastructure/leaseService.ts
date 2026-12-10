import apiClient from '../../../shared/infrastructure/http/apiClient'

export type LeaseStatus = 'DRAFT' | 'ACTIVE' | 'EXPIRED' | 'TERMINATED'

export type AdjustmentIndex = 'NONE' | 'ICL' | 'IPC' | 'CASA_PROPIA' | 'OTHER'

export type RoundingRule = 'NONE' | 'WHOLE_PESO' | 'TEN_PESOS' | 'HUNDRED_PESOS'

export interface LeaseUnit {
  id: string
  number: string
  propertyName: string
  address: string
  city: string
}

export interface LeaseTenant {
  id: string
  name: string
  email: string
}

export interface LeaseAgreement {
  id: string
  status: LeaseStatus
  startsAt: string
  endsAt: string
  monthlyRent: number
  deposit: number
  currency: string
  dueDay: number
  adjustmentIndex: AdjustmentIndex
  adjustmentFrequencyMonths: number | null
  roundingRule: RoundingRule
  unit: LeaseUnit
  tenant: LeaseTenant
}

export interface CreateLeaseInput {
  unitId: string
  tenantId: string
  startsAt: string
  endsAt: string
  monthlyRent: number
  deposit?: number
  currency?: string
  dueDay?: number
  adjustmentIndex?: AdjustmentIndex
  adjustmentFrequencyMonths?: number | null
  roundingRule?: RoundingRule
  status?: Extract<LeaseStatus, 'DRAFT' | 'ACTIVE'>
}

export interface UpdateLeaseInput {
  startsAt?: string
  endsAt?: string
  monthlyRent?: number
  deposit?: number
  currency?: string
  dueDay?: number
  adjustmentIndex?: AdjustmentIndex
  adjustmentFrequencyMonths?: number | null
  roundingRule?: RoundingRule
  status?: Extract<LeaseStatus, 'DRAFT' | 'ACTIVE' | 'TERMINATED'>
}

export const leaseService = {
  async list(): Promise<LeaseAgreement[]> {
    const { data } = await apiClient.get<LeaseAgreement[]>('/leases')
    return data
  },
}
