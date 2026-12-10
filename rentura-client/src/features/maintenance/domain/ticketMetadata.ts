import type { BadgeVariant } from '../../../shared/components/ui/Badge'
import type { MaintenanceCategory, QuoteStatus, TicketPriority, TicketStatus } from '../types'

export const statusLabels: Record<TicketStatus, string> = {
  OPEN: 'Nuevo',
  IN_PROGRESS: 'En progreso',
  WAITING_QUOTE: 'Presupuesto solicitado',
  APPROVED: 'Presupuesto aprobado',
  RESOLVED: 'Resuelto',
  CANCELLED: 'Cancelado',
}

export const statusBadge: Record<TicketStatus, BadgeVariant> = {
  OPEN: 'green',
  IN_PROGRESS: 'amber',
  WAITING_QUOTE: 'amber',
  APPROVED: 'green',
  RESOLVED: 'slate',
  CANCELLED: 'rose',
}

export const categoryLabels: Record<MaintenanceCategory, string> = {
  PLUMBING: 'Plomería',
  ELECTRICAL: 'Electricidad',
  GAS: 'Gas',
  CLIMATE_CONTROL: 'Climatización',
  STRUCTURE: 'Estructura',
  APPLIANCE: 'Electrodomésticos',
  COMMON_AREA: 'Espacios comunes',
  OTHER: 'Otro',
}

export const priorityLabels: Record<TicketPriority, string> = {
  LOW: 'Baja',
  NORMAL: 'Normal',
  HIGH: 'Alta',
  EMERGENCY: 'Emergencia',
}

export const priorityBadge: Record<TicketPriority, BadgeVariant> = {
  LOW: 'slate',
  NORMAL: 'slate',
  HIGH: 'amber',
  EMERGENCY: 'rose',
}

export const quoteStatusLabels: Record<QuoteStatus, string> = {
  PENDING: 'Pendiente',
  APPROVED: 'Aprobado',
  REJECTED: 'Rechazado',
}

export const quoteStatusBadge: Record<QuoteStatus, BadgeVariant> = {
  PENDING: 'amber',
  APPROVED: 'green',
  REJECTED: 'rose',
}
