import type { ComponentPropsWithRef, ReactNode } from 'react'

export interface TextareaProps extends ComponentPropsWithRef<'textarea'> {
  error?: string
  label?: ReactNode
}

export function Textarea({ className = '', error, id, label, ref, ...props }: TextareaProps) {
  return (
    <label
      className="block text-xs font-semibold text-(--text-secondary)"
      htmlFor={id}
    >
      {label}
      <textarea
        aria-describedby={error && id ? `${id}-error` : undefined}
        aria-invalid={Boolean(error)}
        className={`
          mt-2 block min-h-24 w-full resize-y rounded-lg border bg-(--surface)
          px-3.5 py-3 font-sans text-sm font-normal
          text-(--text-primary) placeholder:text-(--text-tertiary)
          transition-[border-color,background-color,box-shadow] duration-(--duration-base)
          focus:border-(--brand-forest) focus:outline-none focus:ring-2 focus:ring-(--brand-forest)/15
          disabled:cursor-not-allowed disabled:opacity-50
          ${error ? 'border-(--accent-rose)' : 'border-(--border-strong) hover:border-(--brand-green)'}
          ${className}
        `}
        id={id}
        ref={ref}
        {...props}
      />
      {error && (
        <span
          className="mt-1.5 block font-sans text-xs font-normal text-(--accent-rose)"
          id={id ? `${id}-error` : undefined}
          role="alert"
        >
          {error}
        </span>
      )}
    </label>
  )
}
