export const supportedLocales = ['es-AR', 'es-MX', 'es-ES'] as const

export type SupportedLocale = (typeof supportedLocales)[number]

export function getLocale(): string {
  return localStorage.getItem('rentura.locale') ?? 'es-AR'
}

export function formatCurrency(
  value: number,
  locale: string = getLocale(),
  currency = 'ARS',
): string {
  return new Intl.NumberFormat(locale, {
    style: 'currency',
    currency,
    maximumFractionDigits: 0,
  }).format(value)
}
