import { forwardRef } from 'react'

const variants = {
  primary:
    'bg-[var(--brand-forest)] text-white hover:bg-[var(--brand-forest-deep)] active:brightness-90',
  secondary:
    'bg-transparent text-[var(--brand-ink)] border border-[var(--brand-ink)]/25 hover:border-[var(--brand-ink)] hover:bg-[var(--brand-ink)]/[0.03]',
  accent: 'bg-[var(--brand-green)] text-white hover:bg-[var(--brand-forest)] active:brightness-90',
  ghost:
    'bg-transparent text-[var(--brand-green)] hover:bg-[var(--state-hover)] active:bg-[var(--state-active)]',
  danger: 'bg-[var(--accent-rose)] text-white hover:brightness-95 active:brightness-90',
}

const sizes = {
  sm: 'px-3 py-2 text-xs gap-1.5',
  md: 'px-4 py-2.5 text-xs gap-2',
  lg: 'px-5 py-3.5 text-xs gap-2.5',
}

export const Button = forwardRef(function Button(
  { variant = 'primary', size = 'md', className = '', children, disabled, ...props },
  ref,
) {
  return (
    <button
      className={`
        inline-flex items-center justify-center rounded-lg font-semibold
         transition-colors duration-[var(--duration-base)]
        ease-[var(--ease-out)] disabled:cursor-not-allowed disabled:opacity-50
        ${variants[variant]} ${sizes[size]} ${className}
      `}
      disabled={disabled}
      ref={ref}
      {...props}
    >
      {children}
    </button>
  )
})
