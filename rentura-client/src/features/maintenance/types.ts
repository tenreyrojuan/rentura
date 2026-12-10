export type TicketStatus =
  | 'OPEN'
  | 'IN_PROGRESS'
  | 'WAITING_QUOTE'
  | 'APPROVED'
  | 'RESOLVED'
  | 'CANCELLED'

export type MaintenanceCategory =
  | 'PLUMBING'
  | 'ELECTRICAL'
  | 'GAS'
  | 'CLIMATE_CONTROL'
  | 'STRUCTURE'
  | 'APPLIANCE'
  | 'COMMON_AREA'
  | 'OTHER'

export type TicketPriority = 'LOW' | 'NORMAL' | 'HIGH' | 'EMERGENCY'

export type QuoteStatus = 'PENDING' | 'APPROVED' | 'REJECTED'

export type QuoteDecision = 'APPROVED' | 'REJECTED'

export type UpdateTicketStatusValue = 'IN_PROGRESS' | 'WAITING_QUOTE' | 'RESOLVED' | 'CANCELLED'

export interface MaintenanceUnitView {
  id: string
  number: string
  propertyName: string
}

export interface TicketQuoteView {
  id: string
  ticketId: string
  vendor: string
  amount: number
  notes: string | null
  status: QuoteStatus
  createdAt: string
  approvedAt: string | null
}

export interface MaintenanceTicketView {
  id: string
  title: string
  description: string
  category: MaintenanceCategory
  priority: TicketPriority
  status: TicketStatus
  createdAt: string
  updatedAt: string
  unit: MaintenanceUnitView
  quotes: TicketQuoteView[]
}

export interface MaintenanceTicketsResponse {
  tickets: MaintenanceTicketView[]
  requestableUnits: MaintenanceUnitView[]
}

export interface CreateTicketInput {
  unitId: string
  title: string
  description: string
  category?: MaintenanceCategory
  priority?: TicketPriority
}

export interface AddQuoteInput {
  vendor: string
  amount: number
  notes?: string
}
