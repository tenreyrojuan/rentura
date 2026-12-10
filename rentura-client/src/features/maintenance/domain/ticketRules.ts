import type { MaintenanceTicketView, TicketStatus, UpdateTicketStatusValue } from '../types'

export interface TicketStatusTransition {
  status: UpdateTicketStatusValue
  label: string
  successMessage: string
}

export interface TicketStats {
  total: number
  open: number
  inProgress: number
  waitingQuote: number
  approved: number
  resolved: number
  cancelled: number
  active: number
}

const statusTransitions: Record<TicketStatus, readonly TicketStatusTransition[]> = {
  OPEN: [
    {
      status: 'IN_PROGRESS',
      label: 'Iniciar atención',
      successMessage: 'Ticket iniciado.',
    },
  ],
  IN_PROGRESS: [
    {
      status: 'RESOLVED',
      label: 'Marcar resuelto',
      successMessage: 'Ticket marcado como resuelto.',
    },
  ],
  WAITING_QUOTE: [],
  APPROVED: [
    {
      status: 'RESOLVED',
      label: 'Marcar resuelto',
      successMessage: 'Ticket marcado como resuelto.',
    },
  ],
  RESOLVED: [],
  CANCELLED: [],
}

export function isTicketEditable(status: TicketStatus): boolean {
  return status !== 'RESOLVED' && status !== 'CANCELLED'
}

export function getAllowedStatusTransitions(
  status: TicketStatus,
): readonly TicketStatusTransition[] {
  return statusTransitions[status]
}

export function buildTicketStats(tickets: readonly MaintenanceTicketView[]): TicketStats {
  let open = 0
  let inProgress = 0
  let waitingQuote = 0
  let approved = 0
  let resolved = 0
  let cancelled = 0

  for (const ticket of tickets) {
    switch (ticket.status) {
      case 'OPEN':
        open += 1
        break
      case 'IN_PROGRESS':
        inProgress += 1
        break
      case 'WAITING_QUOTE':
        waitingQuote += 1
        break
      case 'APPROVED':
        approved += 1
        break
      case 'RESOLVED':
        resolved += 1
        break
      case 'CANCELLED':
        cancelled += 1
        break
    }
  }

  return {
    total: tickets.length,
    open,
    inProgress,
    waitingQuote,
    approved,
    resolved,
    cancelled,
    active: tickets.length - resolved - cancelled,
  }
}

export function formatTicketDate(dateIso: string, locale: string): string {
  return new Intl.DateTimeFormat(locale, { dateStyle: 'medium' }).format(new Date(dateIso))
}
