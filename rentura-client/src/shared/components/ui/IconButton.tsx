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
        text-(--text-secondary) transition-colors duration-(--duration-base) ease-(--ease-out)
        hover:bg-(--state-hover) hover:text-(--text-primary)
        active:bg-(--state-active)
        focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-(--focus-ring) focus-visible:ring-offset-2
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
