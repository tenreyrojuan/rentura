export function FieldError({ children, id }) {
  return (
    <span
      className="mt-1.5 block text-xs font-normal text-[var(--accent-rose)]"
      id={id}
      role="alert"
    >
      {children}
    </span>
  )
}
