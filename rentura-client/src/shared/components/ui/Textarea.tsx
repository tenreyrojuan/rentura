import type { ComponentPropsWithRef, ReactNode } from 'react'

export interface TextareaProps extends ComponentPropsWithRef<'textarea'> {
  error?: string
  label?: ReactNode
}

export function Textarea({ className = '', error, id, label, ref, ...props }: TextareaProps) {
  return (
    <label
      className="block text-xs font-semibold text-[var(--text-secondary)]"
      htmlFor={id}
    >
      {label}
      <textarea
        aria-describedby={error && id ? `${id}-error` : undefined}
        aria-invalid={Boolean(error)}
        className={`
          mt-2 block min-h-24 w-full resize-y rounded-lg border bg-[var(--surface)]
          px-3.5 py-3 font-sans text-sm font-normal
          text-[var(--text-primary)] placeholder:text-[var(--text-tertiary)]
          transition-[border-color,background-color,box-shadow] duration-[var(--duration-base)]
          focus:border-[var(--brand-forest)] focus:outline-none focus:ring-2 focus:ring-[var(--brand-forest)]/15
          disabled:cursor-not-allowed disabled:opacity-50
          ${error ? 'border-[var(--accent-rose)]' : 'border-[var(--border-strong)] hover:border-[var(--brand-green)]'}
          ${className}
        `}
        id={id}
        ref={ref}
        {...props}
      />
      {error && (
        <span
          className="mt-1.5 block font-sans text-xs font-normal text-[var(--accent-rose)]"
          id={id ? `${id}-error` : undefined}
          role="alert"
        >
          {error}
        </span>
      )}
    </label>
  )
}
