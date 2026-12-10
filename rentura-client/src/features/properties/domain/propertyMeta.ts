import type { EditableUnitStatus, PropertyStatus, UnitStatus } from '../types'

export interface PropertyStatusMeta {
  label: string
  tone: 'active' | 'inactive'
}

export const propertyStatusMeta: Record<PropertyStatus, PropertyStatusMeta> = {
  ACTIVE: { label: 'Activa', tone: 'active' },
  INACTIVE: { label: 'Archivada', tone: 'inactive' },
}

export interface UnitStatusMeta {
  label: string
}

export const unitStatusMeta: Record<UnitStatus, UnitStatusMeta> = {
  AVAILABLE: { label: 'Disponible' },
  OCCUPIED: { label: 'Ocupada' },
  MAINTENANCE: { label: 'Mantenimiento' },
  INACTIVE: { label: 'Archivada' },
}

export interface EditableUnitStatusOption {
  value: EditableUnitStatus
  label: string
}

export const editableUnitStatusOptions: readonly EditableUnitStatusOption[] = [
  { value: 'AVAILABLE', label: unitStatusMeta.AVAILABLE.label },
  { value: 'MAINTENANCE', label: unitStatusMeta.MAINTENANCE.label },
  { value: 'INACTIVE', label: unitStatusMeta.INACTIVE.label },
]

export const propertyValidationRules = {
  name: {
    required: 'Ingresa un nombre.',
    maxLength: { value: 120, message: 'Máximo 120 caracteres.' },
  },
  address: {
    required: 'Ingresa una dirección.',
    maxLength: { value: 255, message: 'Máximo 255 caracteres.' },
  },
  city: {
    required: 'Ingresa una ciudad.',
    maxLength: { value: 120, message: 'Máximo 120 caracteres.' },
  },
} as const

export const unitValidationRules = {
  createNumber: {
    required: 'Indica el número de unidad.',
    maxLength: { value: 30, message: 'Máximo 30 caracteres.' },
  },
  editNumber: {
    required: 'Indica el identificador de la unidad.',
    maxLength: { value: 30, message: 'Máximo 30 caracteres.' },
  },
  monthlyRent: {
    required: 'Ingresa el alquiler mensual.',
    min: { value: 0.01, message: 'Debe ser mayor a cero.' },
  },
} as const
