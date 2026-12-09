export const supportedLocales = ['es-AR', 'es-MX', 'es-ES']

export function getLocale() {
  return localStorage.getItem('rentura.locale') ?? 'es-AR'
}

export function formatCurrency(value, locale = getLocale()) {
  return new Intl.NumberFormat(locale, {
    style: 'currency',
    currency: 'ARS',
    maximumFractionDigits: 0,
  }).format(value)
}
