const DEFAULT_LOCALE = 'es-AR'

export interface InvitationDateLabels {
  readonly sentLabel: string
  readonly expiresLabel: string | null
}

export function formatTenantDate(
  value: string | null | undefined,
  locale: string = DEFAULT_LOCALE,
): string {
  if (!value) return '—'
  const date = new Date(value)
  if (Number.isNaN(date.getTime())) return '—'
  return new Intl.DateTimeFormat(locale, {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
  }).format(date)
}

export function formatInvitationDates(
  createdAt: string | null | undefined,
  expiresAt?: string | null,
  locale: string = DEFAULT_LOCALE,
): InvitationDateLabels {
  return {
    sentLabel: `Enviada ${formatTenantDate(createdAt, locale)}`,
    expiresLabel: expiresAt ? `Expira ${formatTenantDate(expiresAt, locale)}` : null,
  }
}

export function formatActiveLeaseLabel(count: number | null | undefined): string {
  return count === 1 ? 'contrato activo' : 'contratos activos'
}
