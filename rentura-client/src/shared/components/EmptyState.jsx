export function EmptyState({ title, description, children }) {
  return (
    <div className="border border-dashed border-[var(--border-strong)] bg-transparent px-5 py-10">
      <h3 className="text-xl font-semibold text-[var(--brand-forest)]">{title}</h3>
      <p className="mt-1 max-w-md text-sm leading-relaxed text-[var(--text-secondary)]">
        {description}
      </p>
      {children && <div className="mt-4">{children}</div>}
    </div>
  )
}
