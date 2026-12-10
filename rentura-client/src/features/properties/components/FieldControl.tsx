import type { ComponentPropsWithRef } from 'react'

const fieldVariantStyles = {
  form: {
    label: 'block text-sm font-semibold text-(--text-primary)',
    input:
      'mt-1.5 block w-full rounded-lg border border-(--border-strong) bg-(--surface) px-3.5 py-2.5 text-sm text-(--text-primary) outline-none transition-[border-color,box-shadow] duration-(--duration-base) placeholder:text-(--text-tertiary) hover:border-(--brand-green) focus:border-(--brand-forest) focus:ring-2 focus:ring-(--brand-forest)/15',
  },
  inline: {
    label: 'text-xs font-semibold text-(--text-secondary)',
    input:
      'mt-1 block w-full rounded-lg border border-(--border-strong) bg-(--surface) px-3 py-2 text-sm font-normal text-(--text-primary) outline-none transition-[border-color,box-shadow] duration-(--duration-base) focus:border-(--brand-forest) focus:ring-2 focus:ring-(--brand-forest)/15',
  },
} as const

export interface FieldControlProps extends ComponentPropsWithRef<'input'> {
  error?: string
  id: string
  label: string
  variant: keyof typeof fieldVariantStyles
}

export function FieldControl({ error, id, label, variant, ...inputProps }: FieldControlProps) {
  const styles = fieldVariantStyles[variant]

  return (
    <label
      className={styles.label}
      htmlFor={id}
    >
      {label}
      <input
        aria-describedby={error ? `${id}-error` : undefined}
        aria-invalid={Boolean(error)}
        className={styles.input}
        id={id}
        {...inputProps}
      />
      {error && (
        <span
          className="mt-1 block text-xs font-normal text-(--accent-rose)"
          id={`${id}-error`}
          role="alert"
        >
          {error}
        </span>
      )}
    </label>
  )
}
