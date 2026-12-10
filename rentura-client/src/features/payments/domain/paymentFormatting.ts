export interface PeriodOption {
  value: string
  label: string
}

/** Formats a date into the YYYY-MM period key used by payment charges. */
export function getCurrentPeriod(referenceDate: Date = new Date()): string {
  return `${referenceDate.getFullYear()}-${String(referenceDate.getMonth() + 1).padStart(2, '0')}`
}

/** Generates 14 monthly period options centered around the current month. */
export function buildPeriodOptions(
  locale: string,
  referenceDate: Date = new Date(),
): PeriodOption[] {
  return Array.from({ length: 14 }, (_, index) => {
    const date = new Date(referenceDate.getFullYear(), referenceDate.getMonth() - 11 + index, 1)
    const value = `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}`
    const label = new Intl.DateTimeFormat(locale, { month: 'long', year: 'numeric' }).format(date)
    return { value, label }
  })
}

/** Formats a payment due date using the active locale's medium date style. */
export function formatPaymentDueDate(dueAt: string, locale: string): string {
  return new Intl.DateTimeFormat(locale, { dateStyle: 'medium' }).format(new Date(dueAt))
}

/** Extracts the YYYY-MM-DD portion of an ISO timestamp for HTML date inputs. */
export function toDateInputValue(isoDate: string): string {
  return isoDate.slice(0, 10)
}
