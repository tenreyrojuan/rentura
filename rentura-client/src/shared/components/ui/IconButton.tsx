import type { ComponentPropsWithRef } from 'react'

export interface IconButtonProps extends ComponentPropsWithRef<'button'> {
  label: string
}

export function IconButton({ className = '', children, label, ref, ...props }: IconButtonProps) {
  return (
    <button
      aria-label={label}
      className={`
        inline-grid size-11 place-items-center rounded-lg
        text-[var(--text-secondary)] transition-colors duration-[var(--duration-base)] ease-[var(--ease-out)]
        hover:bg-[var(--state-hover)] hover:text-[var(--text-primary)]
        active:bg-[var(--state-active)]
        focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[var(--focus-ring)] focus-visible:ring-offset-2
        disabled:cursor-not-allowed disabled:opacity-50
        ${className}
      `}
      ref={ref}
      type="button"
      {...props}
    >
      {children}
    </button>
  )
}
