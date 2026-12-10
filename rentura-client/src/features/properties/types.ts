export type PropertyStatus = 'ACTIVE' | 'INACTIVE'

export interface PropertyListItem {
  id: string
  name: string
  address: string
  city: string
  status: PropertyStatus
  units: number
  occupied: number
}

export interface CreatePropertyInput {
  name: string
  address: string
  city: string
}

export interface UpdatePropertyInput {
  name?: string
  address?: string
  city?: string
  status?: PropertyStatus
}

export type UnitStatus = 'AVAILABLE' | 'OCCUPIED' | 'MAINTENANCE' | 'INACTIVE'

export type EditableUnitStatus = Exclude<UnitStatus, 'OCCUPIED'>

export interface UnitListItem {
  id: string
  number: string
  monthlyRent: number
  status: UnitStatus
}

export interface CreateUnitInput {
  number: string
  monthlyRent: number
}

export interface UpdateUnitInput {
  number?: string
  monthlyRent?: number
  status?: EditableUnitStatus
}
