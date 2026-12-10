import type { CreateUnitInput, UnitStatus, UpdateUnitInput } from '../types'

export interface UnitCreateFormValues {
  number: string
  monthlyRent: string
}

export interface UnitRowFormValues {
  number: string
  monthlyRent: number | string
  status: UnitStatus
}

export function toCreateUnitInput(values: UnitCreateFormValues): CreateUnitInput {
  return {
    number: values.number,
    monthlyRent: Number(values.monthlyRent),
  }
}

export function toUpdateUnitInput(
  currentStatus: UnitStatus,
  values: UnitRowFormValues,
): UpdateUnitInput {
  return {
    number: values.number,
    monthlyRent: Number(values.monthlyRent),
    status:
      currentStatus === 'OCCUPIED' || values.status === 'OCCUPIED' ? undefined : values.status,
  }
}
